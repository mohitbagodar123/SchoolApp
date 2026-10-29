# Vidyalaya Offline Sync Protocol Specification (v1)

## 1. Overview
The Vidyalaya Offline Sync Protocol enables mobile (Android) and desktop (Windows) clients to perform classroom writes (attendance marking, marks entry, notes) without active network connectivity. Operations are queued locally in an encrypted client outbox and synced opportunistically when connectivity is restored.

### Key Guarantees
- **At-least-once transmission, exactly-once application**: Every mutation carries a client-generated UUIDv7 `op_id`. The server deduplicates operations against an idempotency store.
- **Never all-or-nothing**: Sync push batches are processed independently per operation; individual failures do not abort valid sibling operations.
- **Deterministic conflict resolution**: Last-write-wins based on `client_marked_at` (clamped to server time $\pm 24\text{ hours}$), with role precedence (`SchoolAdmin` overrides `Teacher`).
- **Monotonic change feed**: Sync pull uses a monotonically increasing `sync_seq` cursor (bigint) avoiding commit-order gaps.

---

## 2. Push Protocol (`POST /api/v1/sync/push`)

### 2.1 Request Schema
Clients bundle queued operations into batches of up to **100 operations** (approx. 200 KB max payload).

```json
{
  "clientId": "018f6731-92b0-7462-8e31-94943216f912",
  "clientVersion": "1.0.0",
  "operations": [
    {
      "opId": "018f6731-92b0-7462-8e31-94943216f913",
      "entityType": "attendance_session",
      "action": "submit",
      "clientTimestamp": "2026-10-29T08:15:00.000Z",
      "payload": {
        "sessionId": "018f6731-92b0-7462-8e31-94943216f901",
        "sectionId": "018f6731-92b0-7462-8e31-94943216f902",
        "date": "2026-10-29",
        "period": null,
        "entries": [
          {
            "studentId": "018f6731-92b0-7462-8e31-94943216f920",
            "status": "Present",
            "remarks": null
          },
          {
            "studentId": "018f6731-92b0-7462-8e31-94943216f921",
            "status": "Absent",
            "remarks": "Fever reported"
          }
        ]
      }
    }
  ]
}
```

### 2.2 Response Schema
The server evaluates each operation and returns an itemized status array:

```json
{
  "batchId": "018f6731-92b0-7462-8e31-94943216f999",
  "serverTime": "2026-10-29T08:15:02.120Z",
  "results": [
    {
      "opId": "018f6731-92b0-7462-8e31-94943216f913",
      "status": "applied",
      "serverSyncSeq": 10420,
      "errorCode": null,
      "errorMessage": null,
      "conflictState": null
    }
  ]
}
```

### 2.3 Status Codes per Operation
- `applied`: The operation was successfully validated, committed, and assigned a `sync_seq`.
- `duplicate`: The operation was previously processed with this `opId` within the 30-day retention window. The cached result is returned without mutating data.
- `rejected`: The operation was invalid, unauthorized, or rejected by business rules (e.g., `ATTENDANCE_CUTOFF_PASSED`, `REASON_REQUIRED`).
- `conflict`: Another client committed a conflicting edit with higher precedence. The current server state is returned in `conflictState`.

---

## 3. Pull Protocol (`GET /api/v1/sync/pull`)

### 3.1 Request Query Parameters
- `scope`: Entity domain to sync (`attendance`, `roster`, `timetable`, `marks`, `inbox`).
- `cursor`: The last acknowledged `sync_seq` (defaults to 0).
- `limit`: Maximum number of records to return (default 50, maximum 500).

### 3.2 Response Schema
```json
{
  "scope": "attendance",
  "cursor": 10420,
  "nextCursor": 10450,
  "hasMore": false,
  "fullResyncRequired": false,
  "serverTime": "2026-10-29T08:16:00.000Z",
  "items": [
    {
      "id": "018f6731-92b0-7462-8e31-94943216f930",
      "sessionId": "018f6731-92b0-7462-8e31-94943216f901",
      "studentId": "018f6731-92b0-7462-8e31-94943216f921",
      "status": "Absent",
      "remarks": "Fever reported",
      "syncSeq": 10420,
      "clientMarkedAt": "2026-10-29T08:15:00.000Z",
      "updatedAt": "2026-10-29T08:15:02.120Z"
    }
  ]
}
```

### 3.3 Full Resync Trigger
If the client's `cursor` is older than the server's sequence retention or tombstone window, the server returns `"fullResyncRequired": true`. The client drops its local cache for that scope and performs a clean snapshot reload.

---

## 4. Conflict Resolution Matrix
When multiple edits occur for the same `(tenant_id, session_id, student_id)`:

| Challenger Actor | Incumbent Actor | Resolution Rule | Audit Record |
|---|---|---|---|
| `SchoolAdmin` | `Teacher` | Admin always wins, regardless of timestamps | `ChangedByRole: SchoolAdmin`, reason recorded |
| `Teacher` | `SchoolAdmin` | Rejected with `CONFLICT_PREEMPTED` unless Admin explicitly requested teacher edit | Rejection noted |
| `Teacher A` | `Teacher B` | Latest `client_marked_at` (clamped to ServerTime $\pm 24\text{h}$) wins | Both writes recorded in `attendance_audit` |
| Simultaneous | Simultaneous | Higher UUIDv7 `op_id` wins deterministically | Audit recorded |

---

## 5. Event Emission
Upon successful application of attendance submissions:
1. `AttendanceSubmittedEvent` is written to the outbox table.
2. For every student with status `Absent`, an `AbsenceRecordedEvent` is enqueued in the same transaction for the Messaging module to deliver alerts within 5 minutes (`ATT-011`).
3. If an audit edit corrects an `Absent` entry to `Present`, an `AbsenceCorrectedEvent` is enqueued (`ATT-013`).
