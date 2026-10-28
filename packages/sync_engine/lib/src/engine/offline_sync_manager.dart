import 'dart:async';
import '../models/sync_operation.dart';

abstract class SyncTransport {
  Future<List<String>> pushOperations(List<SyncOperation> operations);
  Future<void> pullUpdates(String cursor);
}

class OfflineSyncManager {
  final SyncTransport _transport;
  final List<SyncOperation> _queue = [];
  final _pendingCountController = StreamController<int>.broadcast();
  bool _isSyncing = false;

  OfflineSyncManager(this._transport);

  Stream<int> get pendingCountStream => _pendingCountController.stream;
  int get pendingCount => _queue.where((op) => op.status == SyncStatus.pendingSync).length;
  bool get isSyncing => _isSyncing;

  Future<SyncOperation> enqueue(String type, Map<String, dynamic> payload) async {
    final op = SyncOperation(type: type, payload: payload);
    _queue.add(op);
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
      final confirmedOpIds = await _transport.pushOperations(pending);

      for (var opId in confirmedOpIds) {
        final index = _queue.indexWhere((o) => o.opId == opId);
        if (index != -1) {
          _queue[index] = _queue[index].copyWith(status: SyncStatus.synced);
          syncedCount++;
        }
      }

      // Remove synced operations
      _queue.removeWhere((op) => op.status == SyncStatus.synced);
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
      rethrow;
    } finally {
      _isSyncing = false;
    }

    return syncedCount;
  }

  void _notifyPendingCount() {
    _pendingCountController.add(pendingCount);
  }

  void dispose() {
    _pendingCountController.close();
  }
}
