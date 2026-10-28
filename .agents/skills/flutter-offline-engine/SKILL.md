---
name: flutter-offline-engine
description: Flutter client architecture, Drift with SQLCipher, offline-first sync engine, Riverpod state, and bilingual i18n for Vidyalaya.
---

# Flutter Offline-First Client Architecture

## 1. Core Principles

1. **Classroom Writes Never Block**: Marking attendance or drafting grades occurs directly into the local encrypted SQLite database (via Drift + SQLCipher).
2. **Idempotent Operations**: Every offline mutation generates a client-side UUIDv7 `op_id`. If retransmitted over flaky cellular networks, the backend returns the cached result without duplicate side-effects.
3. **Explicit Sync States**:
   - `synced`: Confirmed by backend server.
   - `pending_sync`: Saved locally, awaiting upload.
   - `conflict / rejected`: Requires user/admin review.
4. **Optimistic UI with Badge**: Displays an indicator (e.g. "3 unsynced records") when changes are waiting in the local queue.

## 2. Technology Stack

- **Framework**: Flutter (stable channel), Dart 3.x
- **Platforms**: Android (min API 26, target 2 GB RAM budget) & Windows 10/11 x64 Desktop
- **State Management**: Riverpod with `riverpod_generator` (`AsyncNotifier`)
- **Local Database**: Drift with `sqlcipher_flutter_libs`
- **Network**: `dio` with custom interceptors for auth refresh, offline retry, and compression
- **Navigation**: `go_router` with role-based guards (Admin, Teacher, Parent, Student)
- **Localization**: `flutter_localizations` with ARB files for English and Hindi (Devanagari)

## 3. Sync Protocol Endpoints

- `POST /api/v1/sync/push`: Submits a batch of offline operations:
  ```json
  {
    "client_id": "uuid",
    "operations": [
      {
        "op_id": "uuidv7",
        "type": "ATTENDANCE_SESSION_SUBMIT",
        "payload": { ... }
      }
    ]
  }
  ```
- `GET /api/v1/sync/pull?cursor={seq}&entities=attendance,students`: Pulls incremental updates from server since the last sequence cursor.
