import 'dart:convert';
import 'package:core/core.dart';

enum SyncStatus {
  pendingSync,
  synced,
  failed,
  rejected,
  conflict,
}

class SyncOperationResult {
  final String opId;
  final String status;
  final String? errorCode;
  final String? errorMessage;

  const SyncOperationResult({
    required this.opId,
    required this.status,
    this.errorCode,
    this.errorMessage,
  });
}

class SyncOperation {
  final String opId;
  final String type;
  final Map<String, dynamic> payload;
  final SyncStatus status;
  final int retryCount;
  final DateTime createdAt;
  final String? lastError;

  SyncOperation({
    String? opId,
    required this.type,
    required this.payload,
    this.status = SyncStatus.pendingSync,
    this.retryCount = 0,
    DateTime? createdAt,
    this.lastError,
  })  : opId = opId ?? UuidV7.generate(),
        createdAt = createdAt ?? DateTime.now();

  Map<String, dynamic> toJson() => {
        'op_id': opId,
        'type': type,
        'payload': payload,
        'status': status.name,
        'retry_count': retryCount,
        'created_at': createdAt.toIso8601String(),
        'last_error': lastError,
      };

  factory SyncOperation.fromJson(Map<String, dynamic> json) => SyncOperation(
        opId: json['op_id'] as String,
        type: json['type'] as String,
        payload: json['payload'] is String
            ? jsonDecode(json['payload'] as String) as Map<String, dynamic>
            : json['payload'] as Map<String, dynamic>,
        status: SyncStatus.values.byName(json['status'] as String? ?? 'pendingSync'),
        retryCount: json['retry_count'] as int? ?? 0,
        createdAt: DateTime.parse(json['created_at'] as String),
        lastError: json['last_error'] as String?,
      );

  SyncOperation copyWith({
    SyncStatus? status,
    int? retryCount,
    String? lastError,
  }) {
    return SyncOperation(
      opId: opId,
      type: type,
      payload: payload,
      status: status ?? this.status,
      retryCount: retryCount ?? this.retryCount,
      createdAt: createdAt,
      lastError: lastError ?? this.lastError,
    );
  }
}
