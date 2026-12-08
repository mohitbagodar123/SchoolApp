import 'dart:async';
import '../models/sync_operation.dart';

abstract class SyncTransport {
  Future<List<SyncOperationResult>> pushOperations(List<SyncOperation> operations);
  Future<SyncPullBatch> pullUpdates(String cursor);
}

class SyncPullBatch {
  final String cursor;
  final List<Map<String, dynamic>> updates;
  final bool hasMore;

  const SyncPullBatch({required this.cursor, required this.updates, this.hasMore = false});
}

abstract class SyncQueueStore {
  Future<List<SyncOperation>> load();
  Future<void> save(List<SyncOperation> operations);
  Future<String> loadCursor() async => '0';
  Future<void> saveCursor(String cursor) async {}
}

class OfflineSyncManager {
  final SyncTransport _transport;
  final SyncQueueStore? _store;
  final bool _pullEnabled;
  final List<SyncOperation> _queue = [];
  final _pendingCountController = StreamController<int>.broadcast();
  final _pulledUpdatesController = StreamController<List<Map<String, dynamic>>>.broadcast();
  bool _isSyncing = false;
  String _cursor = '0';

  OfflineSyncManager(this._transport, {SyncQueueStore? store, bool pullEnabled = true})
      : _store = store,
        _pullEnabled = pullEnabled;

  Stream<int> get pendingCountStream => _pendingCountController.stream;
  Stream<List<Map<String, dynamic>>> get pulledUpdatesStream => _pulledUpdatesController.stream;
  int get pendingCount => _queue.where((op) => op.status != SyncStatus.synced).length;
  int get needsAttentionCount => _queue.where((op) => op.status == SyncStatus.rejected || op.status == SyncStatus.conflict).length;
  List<SyncOperation> get needsAttentionOperations => List.unmodifiable(
        _queue.where((op) => op.status == SyncStatus.rejected || op.status == SyncStatus.conflict),
      );
  List<SyncOperation> get queuedOperations => List.unmodifiable(_queue);
  bool get isSyncing => _isSyncing;

  Future<void> discardNeedsAttention() async {
    _queue.removeWhere((op) => op.status == SyncStatus.rejected || op.status == SyncStatus.conflict);
    await _persist();
    _notifyPendingCount();
  }

  Future<void> initialize() async {
    if (_store == null) return;
    final loaded = await _store.load();
    _queue
      ..clear()
      ..addAll(loaded);
    _cursor = await _store.loadCursor();
    _notifyPendingCount();
  }

  Future<SyncOperation> enqueue(String type, Map<String, dynamic> payload) async {
    final op = SyncOperation(type: type, payload: payload);
    _queue.add(op);
    await _persist();
    _notifyPendingCount();
    return op;
  }

  Future<int> synchronize() async {
    if (_isSyncing) return 0;

    final pending = _queue.where((op) => op.status == SyncStatus.pendingSync).toList();
    if (pending.isEmpty && !_pullEnabled) return 0;

    _isSyncing = true;
    int syncedCount = 0;

    try {
      if (pending.isNotEmpty) {
        final results = await _transport.pushOperations(pending);

        for (final result in results) {
          final index = _queue.indexWhere((o) => o.opId == result.opId);
          if (index != -1) {
            final status = result.status.toLowerCase();
            if (status == 'applied' || status == 'duplicate') {
              _queue[index] = _queue[index].copyWith(status: SyncStatus.synced);
              syncedCount++;
            } else if (status == 'rejected' || status == 'conflict') {
              final error = [result.errorCode, result.errorMessage]
                  .where((part) => part != null && part.isNotEmpty)
                  .join(': ');
              _queue[index] = _queue[index].copyWith(
                status: status == 'conflict' ? SyncStatus.conflict : SyncStatus.rejected,
                lastError: error.isEmpty ? status : error,
              );
            }
          }
        }

        // Remove synced operations
        _queue.removeWhere((op) => op.status == SyncStatus.synced);
        await _persist();
        _notifyPendingCount();
      }

      try {
        var hasMore = false;
        do {
          final pulled = await _transport.pullUpdates(_cursor);
          if (pulled.updates.isNotEmpty && !_pulledUpdatesController.isClosed) {
            _pulledUpdatesController.add(pulled.updates);
          }
          _cursor = pulled.cursor;
          if (_store != null) await _store.saveCursor(_cursor);
          hasMore = pulled.hasMore;
        } while (hasMore);
      } catch (_) {
        // A failed pull must not turn already-accepted push operations into retry attempts.
      }
    } catch (e) {
      // Mark failed attempts for retry
      for (var op in pending) {
        final index = _queue.indexWhere((o) => o.opId == op.opId);
        if (index != -1) {
          _queue[index] = _queue[index].copyWith(
            retryCount: _queue[index].retryCount + 1,
            lastError: e.toString(),
          );
        }
      }
      await _persist();
      rethrow;
    } finally {
      _isSyncing = false;
    }

    return syncedCount;
  }

  Future<void> _persist() async {
    if (_store != null) {
      await _store.save(_queue);
    }
  }

  void _notifyPendingCount() {
    if (!_pendingCountController.isClosed) {
      _pendingCountController.add(pendingCount);
    }
  }

  void dispose() {
    _pendingCountController.close();
    _pulledUpdatesController.close();
  }
}
