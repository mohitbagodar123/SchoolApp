import 'dart:convert';
import 'dart:math';

import 'package:api_client/api_client.dart';
import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../../../core/state/app_providers.dart';

String generateUuidV7() {
  final nowMs = DateTime.now().toUtc().millisecondsSinceEpoch;
  final rng = Random.secure();
  final bytes = List<int>.generate(16, (_) => rng.nextInt(256));
  bytes[0] = (nowMs >> 40) & 0xFF;
  bytes[1] = (nowMs >> 32) & 0xFF;
  bytes[2] = (nowMs >> 24) & 0xFF;
  bytes[3] = (nowMs >> 16) & 0xFF;
  bytes[4] = (nowMs >> 8) & 0xFF;
  bytes[5] = nowMs & 0xFF;
  bytes[6] = (bytes[6] & 0x0F) | 0x70;
  bytes[8] = (bytes[8] & 0x3F) | 0x80;

  String hex(int b) => b.toRadixString(16).padLeft(2, '0');
  final h = bytes.map(hex).join();
  return '${h.substring(0, 8)}-${h.substring(8, 12)}-${h.substring(12, 16)}-${h.substring(16, 20)}-${h.substring(20)}';
}

class ConcernSummary {
  final String id;
  final String ticketNumber;
  final String recipientType;
  final String category;
  final String priority;
  final String status;
  final String subject;
  final String descriptionPreview;
  final String? studentId;
  final String? studentName;
  final String? sectionId;
  final String parentDisplayName;
  final bool isAnonymous;
  final bool isEscalated;
  final bool callbackRequested;
  final String? callbackMode;
  final String? preferredCallbackSlot;
  final DateTime? callbackScheduledAt;
  final int messageCount;
  final bool canParentEscalate;
  final DateTime createdAt;
  final DateTime updatedAt;
  final bool isPendingOffline;

  const ConcernSummary({
    required this.id,
    required this.ticketNumber,
    required this.recipientType,
    required this.category,
    required this.priority,
    required this.status,
    required this.subject,
    required this.descriptionPreview,
    this.studentId,
    this.studentName,
    this.sectionId,
    required this.parentDisplayName,
    required this.isAnonymous,
    required this.isEscalated,
    required this.callbackRequested,
    this.callbackMode,
    this.preferredCallbackSlot,
    this.callbackScheduledAt,
    required this.messageCount,
    required this.canParentEscalate,
    required this.createdAt,
    required this.updatedAt,
    this.isPendingOffline = false,
  });

  factory ConcernSummary.fromJson(Map<String, dynamic> json) {
    return ConcernSummary(
      id: (json['id'] ?? '').toString(),
      ticketNumber: (json['ticketNumber'] ?? '').toString(),
      recipientType: (json['recipientType'] ?? 'ClassTeacher').toString(),
      category: (json['category'] ?? 'Other').toString(),
      priority: (json['priority'] ?? 'Normal').toString(),
      status: (json['status'] ?? 'Open').toString(),
      subject: (json['subject'] ?? '').toString(),
      descriptionPreview: (json['descriptionPreview'] ?? '').toString(),
      studentId: json['studentId']?.toString(),
      studentName: json['studentName']?.toString(),
      sectionId: json['sectionId']?.toString(),
      parentDisplayName: (json['parentDisplayName'] ?? 'Parent').toString(),
      isAnonymous: json['isAnonymous'] == true,
      isEscalated: json['isEscalated'] == true,
      callbackRequested: json['callbackRequested'] == true,
      callbackMode: json['callbackMode']?.toString(),
      preferredCallbackSlot: json['preferredCallbackSlot']?.toString(),
      callbackScheduledAt: DateTime.tryParse(json['callbackScheduledAt']?.toString() ?? ''),
      messageCount: (json['messageCount'] as num?)?.toInt() ?? 0,
      canParentEscalate: json['canParentEscalate'] == true,
      createdAt: DateTime.tryParse(json['createdAt']?.toString() ?? '') ?? DateTime.now(),
      updatedAt: DateTime.tryParse(json['updatedAt']?.toString() ?? '') ?? DateTime.now(),
    );
  }
}

class ConcernMessageItem {
  final String id;
  final String concernId;
  final String senderUserId;
  final String senderRole;
  final String senderDisplayName;
  final String body;
  final List<String> attachmentUrls;
  final bool isInternalNote;
  final bool isSystemEvent;
  final DateTime createdAt;

  const ConcernMessageItem({
    required this.id,
    required this.concernId,
    required this.senderUserId,
    required this.senderRole,
    required this.senderDisplayName,
    required this.body,
    required this.attachmentUrls,
    required this.isInternalNote,
    required this.isSystemEvent,
    required this.createdAt,
  });

  factory ConcernMessageItem.fromJson(Map<String, dynamic> json) {
    return ConcernMessageItem(
      id: (json['id'] ?? '').toString(),
      concernId: (json['concernId'] ?? '').toString(),
      senderUserId: (json['senderUserId'] ?? '').toString(),
      senderRole: (json['senderRole'] ?? 'User').toString(),
      senderDisplayName: (json['senderDisplayName'] ?? 'User').toString(),
      body: (json['body'] ?? '').toString(),
      attachmentUrls: (json['attachmentUrls'] as List<dynamic>? ?? const [])
          .map((e) => e.toString())
          .toList(),
      isInternalNote: json['isInternalNote'] == true,
      isSystemEvent: json['isSystemEvent'] == true,
      createdAt: DateTime.tryParse(json['createdAt']?.toString() ?? '') ?? DateTime.now(),
    );
  }
}

class ConcernDetail {
  final String id;
  final String ticketNumber;
  final String recipientType;
  final String category;
  final String priority;
  final String status;
  final String subject;
  final String description;
  final String? studentId;
  final String? studentName;
  final String? sectionId;
  final String parentDisplayName;
  final bool isAnonymous;
  final bool isEscalated;
  final DateTime? escalatedAt;
  final String? escalationReason;
  final bool callbackRequested;
  final String? callbackMode;
  final String? preferredCallbackSlot;
  final DateTime? callbackScheduledAt;
  final String? callbackNotes;
  final List<String> attachmentUrls;
  final bool canParentEscalate;
  final bool canParentReopen;
  final DateTime? resolvedAt;
  final DateTime? closedAt;
  final DateTime createdAt;
  final DateTime updatedAt;
  final List<ConcernMessageItem> messages;

  const ConcernDetail({
    required this.id,
    required this.ticketNumber,
    required this.recipientType,
    required this.category,
    required this.priority,
    required this.status,
    required this.subject,
    required this.description,
    this.studentId,
    this.studentName,
    this.sectionId,
    required this.parentDisplayName,
    required this.isAnonymous,
    required this.isEscalated,
    this.escalatedAt,
    this.escalationReason,
    required this.callbackRequested,
    this.callbackMode,
    this.preferredCallbackSlot,
    this.callbackScheduledAt,
    this.callbackNotes,
    required this.attachmentUrls,
    required this.canParentEscalate,
    required this.canParentReopen,
    this.resolvedAt,
    this.closedAt,
    required this.createdAt,
    required this.updatedAt,
    required this.messages,
  });

  factory ConcernDetail.fromJson(Map<String, dynamic> json) {
    return ConcernDetail(
      id: (json['id'] ?? '').toString(),
      ticketNumber: (json['ticketNumber'] ?? '').toString(),
      recipientType: (json['recipientType'] ?? 'ClassTeacher').toString(),
      category: (json['category'] ?? 'Other').toString(),
      priority: (json['priority'] ?? 'Normal').toString(),
      status: (json['status'] ?? 'Open').toString(),
      subject: (json['subject'] ?? '').toString(),
      description: (json['description'] ?? '').toString(),
      studentId: json['studentId']?.toString(),
      studentName: json['studentName']?.toString(),
      sectionId: json['sectionId']?.toString(),
      parentDisplayName: (json['parentDisplayName'] ?? 'Parent').toString(),
      isAnonymous: json['isAnonymous'] == true,
      isEscalated: json['isEscalated'] == true,
      escalatedAt: DateTime.tryParse(json['escalatedAt']?.toString() ?? ''),
      escalationReason: json['escalationReason']?.toString(),
      callbackRequested: json['callbackRequested'] == true,
      callbackMode: json['callbackMode']?.toString(),
      preferredCallbackSlot: json['preferredCallbackSlot']?.toString(),
      callbackScheduledAt: DateTime.tryParse(json['callbackScheduledAt']?.toString() ?? ''),
      callbackNotes: json['callbackNotes']?.toString(),
      attachmentUrls: (json['attachmentUrls'] as List<dynamic>? ?? const [])
          .map((e) => e.toString())
          .toList(),
      canParentEscalate: json['canParentEscalate'] == true,
      canParentReopen: json['canParentReopen'] == true,
      resolvedAt: DateTime.tryParse(json['resolvedAt']?.toString() ?? ''),
      closedAt: DateTime.tryParse(json['closedAt']?.toString() ?? ''),
      createdAt: DateTime.tryParse(json['createdAt']?.toString() ?? '') ?? DateTime.now(),
      updatedAt: DateTime.tryParse(json['updatedAt']?.toString() ?? '') ?? DateTime.now(),
      messages: (json['messages'] as List<dynamic>? ?? const [])
          .whereType<Map>()
          .map((e) => ConcernMessageItem.fromJson(Map<String, dynamic>.from(e)))
          .toList(),
    );
  }
}

class ConcernsState {
  final bool loading;
  final bool syncing;
  final List<ConcernSummary> concerns;
  final List<Map<String, dynamic>> pendingOfflinePayloads;
  final String? error;

  const ConcernsState({
    this.loading = false,
    this.syncing = false,
    this.concerns = const [],
    this.pendingOfflinePayloads = const [],
    this.error,
  });

  ConcernsState copyWith({
    bool? loading,
    bool? syncing,
    List<ConcernSummary>? concerns,
    List<Map<String, dynamic>>? pendingOfflinePayloads,
    String? error,
  }) {
    return ConcernsState(
      loading: loading ?? this.loading,
      syncing: syncing ?? this.syncing,
      concerns: concerns ?? this.concerns,
      pendingOfflinePayloads: pendingOfflinePayloads ?? this.pendingOfflinePayloads,
      error: error,
    );
  }
}

class ConcernsNotifier extends StateNotifier<ConcernsState> {
  final VidyalayaApiClient _api;
  final AuthState _auth;

  ConcernsNotifier(this._api, this._auth) : super(const ConcernsState()) {
    load();
  }

  String get _queueKey =>
      'offline_concerns_${_auth.tenantId ?? 'anon'}_${_auth.userId ?? 'anon'}';

  Future<List<Map<String, dynamic>>> _readQueue() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_queueKey);
    if (raw == null || raw.isEmpty) return [];
    final decoded = jsonDecode(raw) as List<dynamic>;
    return decoded.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
  }

  Future<void> _writeQueue(List<Map<String, dynamic>> items) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_queueKey, jsonEncode(items));
  }

  Future<void> load({
    String? status,
    String? category,
    bool escalatedOnly = false,
    bool callbackRequestedOnly = false,
  }) async {
    state = state.copyWith(loading: true, error: null);
    final pending = await _readQueue();

    if (_auth.isDemoMode) {
      state = state.copyWith(
        loading: false,
        pendingOfflinePayloads: pending,
        concerns: _demoConcerns(),
      );
      return;
    }

    try {
      // Attempt to flush pending offline concerns first when online
      if (pending.isNotEmpty) {
        await syncPendingConcerns(reloadAfter: false);
      }
      final updatedPending = await _readQueue();
      final list = _auth.isParent
          ? await _api.getMyConcerns(status: status)
          : await _api.getAssignedConcerns(
              status: status,
              category: category,
              escalatedOnly: escalatedOnly,
              callbackRequestedOnly: callbackRequestedOnly,
            );

      final parsed = [
        ...updatedPending.map(_pendingToSummary),
        ...list.map(ConcernSummary.fromJson),
      ];
      state = state.copyWith(
        loading: false,
        concerns: parsed,
        pendingOfflinePayloads: updatedPending,
      );
    } catch (e) {
      state = state.copyWith(
        loading: false,
        pendingOfflinePayloads: pending,
        concerns: pending.map(_pendingToSummary).toList(),
        error: e.toString(),
      );
    }
  }

  Future<bool> submitConcern(Map<String, dynamic> payload) async {
    final withOpId = {
      ...payload,
      'operationId': payload['operationId'] ?? generateUuidV7(),
    };

    if (_auth.isDemoMode) {
      final demoItem = _pendingToSummary(withOpId).copyWithDemo();
      state = state.copyWith(concerns: [demoItem, ...state.concerns]);
      return true;
    }

    try {
      await _api.createConcern(withOpId);
      await load();
      return true;
    } on DioException catch (e) {
      if (e.type == DioExceptionType.connectionError ||
          e.type == DioExceptionType.connectionTimeout ||
          e.type == DioExceptionType.receiveTimeout) {
        final queue = await _readQueue();
        queue.insert(0, withOpId);
        await _writeQueue(queue);
        state = state.copyWith(
          pendingOfflinePayloads: queue,
          concerns: [_pendingToSummary(withOpId), ...state.concerns],
        );
        return false; // Queued offline
      }
      rethrow;
    }
  }

  Future<int> syncPendingConcerns({bool reloadAfter = true}) async {
    final queue = await _readQueue();
    if (queue.isEmpty) return 0;

    state = state.copyWith(syncing: true);
    final remaining = <Map<String, dynamic>>[];
    var synced = 0;

    for (final item in queue) {
      try {
        await _api.createConcern(item);
        synced++;
      } catch (_) {
        remaining.add(item);
      }
    }

    await _writeQueue(remaining);
    state = state.copyWith(syncing: false, pendingOfflinePayloads: remaining);
    if (reloadAfter && synced > 0) {
      await load();
    }
    return synced;
  }

  ConcernSummary _pendingToSummary(Map<String, dynamic> p) {
    final desc = (p['description'] ?? '').toString();
    return ConcernSummary(
      id: 'offline-${p['operationId']}',
      ticketNumber: 'PENDING-SYNC',
      recipientType: (p['recipientType'] ?? 'ClassTeacher').toString(),
      category: (p['category'] ?? 'Other').toString(),
      priority: (p['priority'] ?? 'Normal').toString(),
      status: 'Open',
      subject: (p['subject'] ?? '').toString(),
      descriptionPreview: desc.length <= 140 ? desc : '${desc.substring(0, 137)}...',
      studentId: p['studentId']?.toString(),
      sectionId: p['sectionId']?.toString(),
      parentDisplayName: p['isAnonymous'] == true ? 'Anonymous Parent' : 'Parent',
      isAnonymous: p['isAnonymous'] == true,
      isEscalated: false,
      callbackRequested: p['callbackRequested'] == true,
      callbackMode: p['callbackMode']?.toString(),
      preferredCallbackSlot: p['preferredCallbackSlot']?.toString(),
      messageCount: 0,
      canParentEscalate: false,
      createdAt: DateTime.now(),
      updatedAt: DateTime.now(),
      isPendingOffline: true,
    );
  }

  List<ConcernSummary> _demoConcerns() {
    final now = DateTime.now();
    return [
      ConcernSummary(
        id: 'demo-concern-1',
        ticketNumber: 'CN-261207-A1B2C3',
        recipientType: 'ClassTeacher',
        category: 'Academic',
        priority: 'Normal',
        status: 'InProgress',
        subject: 'Extra practice worksheet for Maths',
        descriptionPreview: 'Aarav missed two days due to fever; could you share the fractions worksheet?',
        studentId: 'c-1',
        studentName: 'Aarav Sharma',
        parentDisplayName: 'Rajesh Sharma',
        isAnonymous: false,
        isEscalated: false,
        callbackRequested: true,
        callbackMode: 'PhoneCall',
        preferredCallbackSlot: 'Afternoon (12-3 PM)',
        messageCount: 2,
        canParentEscalate: false,
        createdAt: now.subtract(const Duration(hours: 6)),
        updatedAt: now.subtract(const Duration(hours: 2)),
      ),
      ConcernSummary(
        id: 'demo-concern-2',
        ticketNumber: 'CN-261205-D4E5F6',
        recipientType: 'Principal',
        category: 'Transport',
        priority: 'Urgent',
        status: 'Open',
        subject: 'Bus Route 4 morning pickup delay',
        descriptionPreview: 'Bus Route 4 has been arriving 20 minutes late at Sector 14 stop this week.',
        parentDisplayName: 'Anonymous Parent',
        isAnonymous: true,
        isEscalated: true,
        callbackRequested: false,
        messageCount: 1,
        canParentEscalate: true,
        createdAt: now.subtract(const Duration(hours: 30)),
        updatedAt: now.subtract(const Duration(hours: 12)),
      ),
    ];
  }
}

extension on ConcernSummary {
  ConcernSummary copyWithDemo() => ConcernSummary(
        id: generateUuidV7(),
        ticketNumber: 'CN-DEMO-${DateTime.now().millisecondsSinceEpoch % 10000}',
        recipientType: recipientType,
        category: category,
        priority: priority,
        status: status,
        subject: subject,
        descriptionPreview: descriptionPreview,
        studentId: studentId,
        studentName: studentName,
        sectionId: sectionId,
        parentDisplayName: parentDisplayName,
        isAnonymous: isAnonymous,
        isEscalated: isEscalated,
        callbackRequested: callbackRequested,
        callbackMode: callbackMode,
        preferredCallbackSlot: preferredCallbackSlot,
        callbackScheduledAt: callbackScheduledAt,
        messageCount: 0,
        canParentEscalate: false,
        createdAt: createdAt,
        updatedAt: updatedAt,
        isPendingOffline: false,
      );
}

final concernsProvider = StateNotifierProvider<ConcernsNotifier, ConcernsState>((ref) {
  final api = ref.watch(apiClientProvider);
  final auth = ref.watch(authProvider);
  return ConcernsNotifier(api, auth);
});
