import 'dart:async';
import '../models/sync_operation.dart';

abstract class SyncTransport {
  Future<List<SyncOperationResult>> pushOperations(List<SyncOperation> operations);
  Future<void> pullUpdates(String cursor);
}

abstract class SyncQueueStore {
  Future<List<SyncOperation>> load();
  Future<void> save(List<SyncOperation> operations);
}

class OfflineSyncManager {
  final SyncTransport _transport;
  final SyncQueueStore? _store;
  final List<SyncOperation> _queue = [];
  final _pendingCountController = StreamController<int>.broadcast();
  bool _isSyncing = false;

  OfflineSyncManager(this._transport, {SyncQueueStore? store}) : _store = store;

  Stream<int> get pendingCountStream => _pendingCountController.stream;
  int get pendingCount => _queue.where((op) => op.status != SyncStatus.synced).length;
  int get needsAttentionCount => _queue.where((op) => op.status == SyncStatus.rejected || op.status == SyncStatus.conflict).length;
  List<SyncOperation> get queuedOperations => List.unmodifiable(_queue);
  bool get isSyncing => _isSyncing;

  Future<void> initialize() async {
    if (_store == null) return;
    final loaded = await _store.load();
    _queue
      ..clear()
      ..addAll(loaded);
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
    if (pending.isEmpty) return 0;

    _isSyncing = true;
    int syncedCount = 0;

    try {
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
  }
}
