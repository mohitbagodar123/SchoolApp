import 'dart:async';
import 'dart:convert';

import 'package:api_client/api_client.dart';
import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:local_notifier/local_notifier.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../../../core/state/app_providers.dart';

class InboxNotification {
  final String deliveryId;
  final String notificationId;
  final String title;
  final String body;
  final String type;
  final String priority;
  final String channel;
  final bool requiresAction;
  final String? actionResponse;
  final bool isRead;
  final DateTime sentAt;
  final String? targetRoute;
  final Map<String, String> metadata;
  final List<String> attachments;

  const InboxNotification({
    required this.deliveryId,
    required this.notificationId,
    required this.title,
    required this.body,
    required this.type,
    required this.priority,
    required this.channel,
    required this.requiresAction,
    this.actionResponse,
    required this.isRead,
    required this.sentAt,
    this.targetRoute,
    this.metadata = const {},
    this.attachments = const [],
  });

  bool get isCritical => priority.toLowerCase() == 'critical';
  bool get isAcknowledged => actionResponse != null && actionResponse!.isNotEmpty;

  InboxNotification copyWith({
    bool? isRead,
    String? actionResponse,
  }) {
    return InboxNotification(
      deliveryId: deliveryId,
      notificationId: notificationId,
      title: title,
      body: body,
      type: type,
      priority: priority,
      channel: channel,
      requiresAction: requiresAction,
      actionResponse: actionResponse ?? this.actionResponse,
      isRead: isRead ?? this.isRead,
      sentAt: sentAt,
      targetRoute: targetRoute,
      metadata: metadata,
      attachments: attachments,
    );
  }

  factory InboxNotification.fromJson(Map<String, dynamic> json) {
    final rawMeta = json['metadata'];
    final meta = <String, String>{};
    if (rawMeta is Map) {
      for (final entry in rawMeta.entries) {
        if (entry.value != null) {
          meta[entry.key.toString()] = entry.value.toString();
        }
      }
    }

    final rawAttachments = json['attachments'];
    final attachments = rawAttachments is List
        ? rawAttachments.where((e) => e != null && e.toString().isNotEmpty).map((e) => e.toString()).toList()
        : const <String>[];

    return InboxNotification(
      deliveryId: (json['deliveryId'] ?? json['id'] ?? '').toString(),
      notificationId: (json['notificationId'] ?? '').toString(),
      title: (json['title'] ?? '').toString(),
      body: (json['body'] ?? '').toString(),
      type: (json['type'] ?? 'Announcement').toString(),
      priority: (json['priority'] ?? 'Default').toString(),
      channel: (json['channel'] ?? 'InApp').toString(),
      requiresAction: json['requiresAction'] == true,
      actionResponse: json['actionResponse']?.toString(),
      isRead: json['isRead'] == true,
      sentAt: DateTime.tryParse((json['sentAt'] ?? '').toString()) ?? DateTime.now(),
      targetRoute: json['targetRoute']?.toString(),
      metadata: meta,
      attachments: attachments,
    );
  }

  Map<String, dynamic> toJson() => {
        'deliveryId': deliveryId,
        'notificationId': notificationId,
        'title': title,
        'body': body,
        'type': type,
        'priority': priority,
        'channel': channel,
        'requiresAction': requiresAction,
        'actionResponse': actionResponse,
        'isRead': isRead,
        'sentAt': sentAt.toUtc().toIso8601String(),
        'targetRoute': targetRoute,
        'metadata': metadata,
        'attachments': attachments,
      };
}

class NotificationCenterState {
  final List<InboxNotification> items;
  final int unreadCount;
  final bool isLoading;
  final bool isRealtimeConnected;
  final String? errorMessage;

  const NotificationCenterState({
    this.items = const [],
    this.unreadCount = 0,
    this.isLoading = false,
    this.isRealtimeConnected = false,
    this.errorMessage,
  });

  NotificationCenterState copyWith({
    List<InboxNotification>? items,
    int? unreadCount,
    bool? isLoading,
    bool? isRealtimeConnected,
    String? errorMessage,
  }) {
    return NotificationCenterState(
      items: items ?? this.items,
      unreadCount: unreadCount ?? this.unreadCount,
      isLoading: isLoading ?? this.isLoading,
      isRealtimeConnected: isRealtimeConnected ?? this.isRealtimeConnected,
      errorMessage: errorMessage,
    );
  }
}

final incomingNotificationProvider = StateProvider<InboxNotification?>((ref) => null);

final notificationCenterProvider =
    StateNotifierProvider<NotificationCenterNotifier, NotificationCenterState>((ref) {
  final auth = ref.watch(authProvider);
  final api = ref.read(apiClientProvider);
  final tokenStorage = ref.read(tokenStorageProvider);
  final notifier = NotificationCenterNotifier(ref, auth, api, tokenStorage);
  return notifier;
});

class NotificationCenterNotifier extends StateNotifier<NotificationCenterState> {
  final Ref _ref;
  final AuthState _auth;
  final VidyalayaApiClient _api;
  final TokenStorage _tokenStorage;

  HubConnection? _hubConnection;
  String? _registeredFcmToken;
  final FlutterLocalNotificationsPlugin _localNotifications = FlutterLocalNotificationsPlugin();
  bool _localNotificationsReady = false;
  bool _windowsNotifierReady = false;

  NotificationCenterNotifier(this._ref, this._auth, this._api, this._tokenStorage)
      : super(const NotificationCenterState()) {
    if (_auth.isAuthenticated) {
      unawaited(_initialize());
    }
  }

  String get _cacheKey => 'vidyalaya_inbox_cache_${_auth.userId ?? 'anon'}';

  Future<void> _initialize() async {
    await _initLocalNotifications();
    if (_auth.isDemoMode) {
      _loadDemoItems();
      return;
    }

    await _loadCachedItems();
    await refresh();
    await _connectSignalR();
    await _initFcmIfAvailable();
  }

  void _loadDemoItems() {
    final demo = [
      InboxNotification(
        deliveryId: 'demo-1',
        notificationId: 'demo-n-1',
        title: 'Absence Alert: Aarav Sharma',
        body: 'Your ward Aarav Sharma (Class 10A) was marked absent today at 08:30 AM.',
        type: 'AbsenceAlert',
        priority: 'Critical',
        channel: 'InApp',
        requiresAction: false,
        isRead: false,
        sentAt: DateTime.now().subtract(const Duration(hours: 2)),
        targetRoute: '/attendance/history',
        metadata: const {'studentName': 'Aarav Sharma', 'className': 'Class 10A'},
      ),
      InboxNotification(
        deliveryId: 'demo-2',
        notificationId: 'demo-n-2',
        title: 'Term 1 Parent-Teacher Meeting (PTM) Notice',
        body: 'Dear Parents, PTM will be held on Saturday from 9:30 AM to 1:00 PM. Please acknowledge.',
        type: 'Announcement',
        priority: 'Default',
        channel: 'InApp',
        requiresAction: true,
        isRead: false,
        sentAt: DateTime.now().subtract(const Duration(days: 1)),
        targetRoute: '/inbox',
      ),
    ];
    state = state.copyWith(
      items: demo,
      unreadCount: demo.where((i) => !i.isRead).length,
      isLoading: false,
    );
  }

  Future<void> _initLocalNotifications() async {
    try {
      if (!kIsWeb && defaultTargetPlatform == TargetPlatform.android) {
        const androidSettings = AndroidInitializationSettings('@mipmap/ic_launcher');
        const settings = InitializationSettings(android: androidSettings);
        await _localNotifications.initialize(settings);
        _localNotificationsReady = true;
      } else if (!kIsWeb && defaultTargetPlatform == TargetPlatform.windows) {
        await localNotifier.setup(appName: 'Vidyalaya');
        _windowsNotifierReady = true;
      }
    } catch (_) {
      // Graceful fallback if platform plugin isn't initialized in test/headless mode
    }
  }

  Future<void> _loadCachedItems() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(_cacheKey);
      if (raw == null || raw.isEmpty) return;
      final decoded = jsonDecode(raw) as List<dynamic>;
      final cached = decoded
          .whereType<Map>()
          .map((e) => InboxNotification.fromJson(Map<String, dynamic>.from(e)))
          .toList();
      if (!mounted) return;
      state = state.copyWith(
        items: cached,
        unreadCount: cached.where((i) => !i.isRead).length,
      );
    } catch (_) {
      // Ignore corrupt cache
    }
  }

  Future<void> _saveCachedItems(List<InboxNotification> items) async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final encoded = jsonEncode(items.take(100).map((e) => e.toJson()).toList());
      await prefs.setString(_cacheKey, encoded);
    } catch (_) {
      // Ignore cache write errors
    }
  }

  Future<void> refresh() async {
    if (!_auth.isAuthenticated || _auth.isDemoMode) return;
    state = state.copyWith(isLoading: true, errorMessage: null);
    try {
      final rawItems = await _api.getInbox(page: 1, pageSize: 50);
      final unread = await _api.getUnreadNotificationCount();
      final parsed = rawItems
          .whereType<Map>()
          .map((e) => InboxNotification.fromJson(Map<String, dynamic>.from(e)))
          .toList();
      if (!mounted) return;
      state = state.copyWith(
        items: parsed,
        unreadCount: unread,
        isLoading: false,
      );
      await _saveCachedItems(parsed);
    } catch (e) {
      if (!mounted) return;
      state = state.copyWith(
        isLoading: false,
        errorMessage: 'Could not sync latest notifications.',
      );
    }
  }

  Future<void> _connectSignalR() async {
    try {
      final hubUrl = '${resolveDefaultApiBaseUrl()}/hubs/notifications';
      final connection = HubConnectionBuilder()
          .withUrl(
            hubUrl,
            options: HttpConnectionOptions(
              accessTokenFactory: () async => (await _tokenStorage.getAccessToken()) ?? '',
            ),
          )
          .withAutomaticReconnect()
          .build();

      connection.on('ReceiveNotification', (args) {
        if (args == null || args.isEmpty || args.first is! Map) return;
        final item = InboxNotification.fromJson(Map<String, dynamic>.from(args.first as Map));
        _handleIncomingNotification(item);
      });

      connection.onreconnected(({connectionId}) {
        if (mounted) {
          state = state.copyWith(isRealtimeConnected: true);
          unawaited(refresh());
        }
      });

      connection.onclose(({error}) {
        if (mounted) {
          state = state.copyWith(isRealtimeConnected: false);
        }
      });

      await connection.start();
      _hubConnection = connection;
      debugPrint('[Notifications] SignalR connected to $hubUrl');
      if (mounted) {
        state = state.copyWith(isRealtimeConnected: true);
      }
    } catch (e) {
      debugPrint('[Notifications] SignalR connection failed: $e');
    }
  }

  Future<void> _initFcmIfAvailable() async {
    if (kIsWeb || defaultTargetPlatform != TargetPlatform.android) return;
    try {
      await Firebase.initializeApp();
      final messaging = FirebaseMessaging.instance;
      await messaging.requestPermission();
      final token = await messaging.getToken();
      if (token != null && token.isNotEmpty) {
        _registeredFcmToken = token;
        await _api.registerDeviceToken(token: token, platform: 'android');
        debugPrint('[Notifications] Registered FCM token (${token.length} chars)');
      } else {
        debugPrint('[Notifications] FCM getToken() returned null/empty');
      }

      FirebaseMessaging.onMessage.listen((RemoteMessage message) {
        final data = message.data;
        final item = InboxNotification(
          deliveryId: data['deliveryId']?.toString() ?? message.messageId ?? DateTime.now().toIso8601String(),
          notificationId: data['notificationId']?.toString() ?? '',
          title: message.notification?.title ?? data['title']?.toString() ?? 'Vidyalaya',
          body: message.notification?.body ?? data['body']?.toString() ?? '',
          type: data['type']?.toString() ?? 'Announcement',
          priority: data['priority']?.toString() ?? 'Default',
          channel: 'Push',
          requiresAction: false,
          isRead: false,
          sentAt: DateTime.now(),
          targetRoute: data['targetRoute']?.toString(),
        );
        _handleIncomingNotification(item);
      });
    } catch (e) {
      debugPrint('[Notifications] FCM init/registration failed: $e');
    }
  }

  void _handleIncomingNotification(InboxNotification item) {
    if (!mounted) return;
    final exists = state.items.any((existing) => existing.deliveryId == item.deliveryId);
    final updatedItems = exists ? state.items : [item, ...state.items];
    final updatedUnread = exists ? state.unreadCount : state.unreadCount + (item.isRead ? 0 : 1);

    state = state.copyWith(
      items: updatedItems,
      unreadCount: updatedUnread,
    );
    unawaited(_saveCachedItems(updatedItems));

    _ref.read(incomingNotificationProvider.notifier).state = item;
    unawaited(_showOsNotification(item));
  }

  Future<void> _showOsNotification(InboxNotification item) async {
    try {
      if (_localNotificationsReady) {
        const androidDetails = AndroidNotificationDetails(
          'vidyalaya_alerts',
          'Vidyalaya Alerts',
          importance: Importance.high,
          priority: Priority.high,
        );
        await _localNotifications.show(
          item.deliveryId.hashCode,
          item.title,
          item.body,
          const NotificationDetails(android: androidDetails),
        );
      } else if (_windowsNotifierReady) {
        final notification = LocalNotification(
          title: item.title,
          body: item.body,
        );
        await notification.show();
      }
    } catch (_) {
      // Best-effort OS notification
    }
  }

  Future<void> markAsRead(InboxNotification item) async {
    if (item.isRead) return;
    final updated = state.items
        .map((i) => i.deliveryId == item.deliveryId ? i.copyWith(isRead: true) : i)
        .toList();
    state = state.copyWith(
      items: updated,
      unreadCount: (state.unreadCount - 1).clamp(0, 9999),
    );
    await _saveCachedItems(updated);

    if (!_auth.isDemoMode && item.deliveryId.isNotEmpty) {
      try {
        await _api.markNotificationRead(item.deliveryId);
      } catch (_) {}
    }
  }

  Future<void> markAllAsRead() async {
    final updated = state.items.map((i) => i.copyWith(isRead: true)).toList();
    state = state.copyWith(items: updated, unreadCount: 0);
    await _saveCachedItems(updated);

    if (!_auth.isDemoMode) {
      try {
        await _api.markAllNotificationsRead();
      } catch (_) {}
    }
  }

  Future<void> acknowledge(InboxNotification item) async {
    final updated = state.items
        .map((i) => i.deliveryId == item.deliveryId
            ? i.copyWith(isRead: true, actionResponse: 'Acknowledged')
            : i)
        .toList();
    final unreadDecrement = item.isRead ? 0 : 1;
    state = state.copyWith(
      items: updated,
      unreadCount: (state.unreadCount - unreadDecrement).clamp(0, 9999),
    );
    await _saveCachedItems(updated);

    if (!_auth.isDemoMode && item.deliveryId.isNotEmpty) {
      try {
        await _api.submitDeliveryAction(item.deliveryId, 'Acknowledged');
        await _api.acknowledgeDelivery(item.deliveryId);
        await _api.markNotificationRead(item.deliveryId);
      } catch (_) {}
    }
  }

  @override
  void dispose() {
    final token = _registeredFcmToken;
    if (token != null && token.isNotEmpty && !_auth.isDemoMode) {
      unawaited(_api.unregisterDeviceToken(token));
    }
    final hub = _hubConnection;
    if (hub != null) {
      unawaited(hub.stop());
    }
    super.dispose();
  }
}
