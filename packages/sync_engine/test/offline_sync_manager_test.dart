import 'package:sync_engine/sync_engine.dart';
import 'package:test/test.dart';

class _FakeTransport implements SyncTransport {
  bool shouldFail = false;
  final List<List<SyncOperation>> pushedBatches = [];

  @override
  Future<List<SyncOperationResult>> pushOperations(List<SyncOperation> operations) async {
    if (shouldFail) {
      throw Exception('Network offline');
    }
    pushedBatches.add(operations);
    return operations
        .map((o) => SyncOperationResult(opId: o.opId, status: 'applied'))
        .toList();
  }

  @override
  Future<SyncPullBatch> pullUpdates(String cursor) async =>
      SyncPullBatch(cursor: cursor, updates: const []);
}

class _InMemoryQueueStore implements SyncQueueStore {
  List<SyncOperation> stored = [];
  String cursor = '0';

  @override
  Future<List<SyncOperation>> load() async => List.of(stored);

  @override
  Future<void> save(List<SyncOperation> operations) async {
    stored = List.of(operations);
  }

  @override
  Future<String> loadCursor() async => cursor;

  @override
  Future<void> saveCursor(String cursor) async {
    this.cursor = cursor;
  }
}

void main() {
  test('OfflineSyncManager persists queued ops and clears after sync', () async {
    final transport = _FakeTransport();
    final store = _InMemoryQueueStore();
    final manager = OfflineSyncManager(transport, store: store);

    final op = await manager.enqueue('attendance_session', {'sectionId': 'sec-1'});
    expect(manager.pendingCount, equals(1));
    expect(store.stored, hasLength(1));

    // Rehydrate in a new manager instance to verify persistence
    final restored = OfflineSyncManager(transport, store: store);
    await restored.initialize();
    expect(restored.pendingCount, equals(1));
    expect(restored.queuedOperations.first.opId, equals(op.opId));

    final syncedCount = await restored.synchronize();
    expect(syncedCount, equals(1));
    expect(restored.pendingCount, equals(0));
    expect(store.stored, isEmpty);
  });

  test('OfflineSyncManager increments retryCount on failure', () async {
    final transport = _FakeTransport()..shouldFail = true;
    final store = _InMemoryQueueStore();
    final manager = OfflineSyncManager(transport, store: store);

    await manager.enqueue('attendance_entry', {'studentId': 's-1'});

    await expectLater(manager.synchronize(), throwsException);
    expect(manager.pendingCount, equals(1));
    expect(manager.queuedOperations.first.retryCount, equals(1));
    expect(store.stored.first.retryCount, equals(1));
  });
}
