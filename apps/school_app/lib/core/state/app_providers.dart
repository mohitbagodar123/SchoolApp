import 'dart:async';
import 'dart:convert';
import 'dart:math';
import 'package:cryptography/cryptography.dart';
import 'package:api_client/api_client.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:sync_engine/sync_engine.dart';

String resolveDefaultApiBaseUrl() {
  const configured = String.fromEnvironment('API_BASE_URL');
  if (configured.isNotEmpty) {
    if (kReleaseMode && !configured.startsWith('https://')) {
      throw StateError('API_BASE_URL must use https:// in release builds.');
    }
    return configured;
  }

  if (kIsWeb) {
    final host = Uri.base.host;
    if (host == 'localhost' || host == '127.0.0.1') {
      return 'http://localhost:5000';
    }
  }

  if (kReleaseMode) {
    return 'https://api.vidyalaya.local';
  }

  if (!kIsWeb && defaultTargetPlatform == TargetPlatform.android) {
    return 'http://10.0.2.2:5000';
  }
  return 'http://localhost:5000';
}

class SecureTokenStorage implements TokenStorage {
  static const _accessKey = 'vidyalaya_access_token';
  static const _refreshKey = 'vidyalaya_refresh_token';
  static const _secureStorage = FlutterSecureStorage();

  Future<void> _migrateLegacyTokens() async {
    final prefs = await SharedPreferences.getInstance();
    final accessToken = prefs.getString(_accessKey);
    final refreshToken = prefs.getString(_refreshKey);
    if (accessToken != null) await _secureStorage.write(key: _accessKey, value: accessToken);
    if (refreshToken != null) await _secureStorage.write(key: _refreshKey, value: refreshToken);
    if (accessToken != null || refreshToken != null) {
      await prefs.remove(_accessKey);
      await prefs.remove(_refreshKey);
    }
  }

  @override
  Future<String?> getAccessToken() async {
    await _migrateLegacyTokens();
    return _secureStorage.read(key: _accessKey);
  }

  @override
  Future<String?> getRefreshToken() async {
    await _migrateLegacyTokens();
    return _secureStorage.read(key: _refreshKey);
  }

  @override
  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {
    await _secureStorage.write(key: _accessKey, value: accessToken);
    await _secureStorage.write(key: _refreshKey, value: refreshToken);
  }

  @override
  Future<void> clearTokens() async {
    await _secureStorage.delete(key: _accessKey);
    await _secureStorage.delete(key: _refreshKey);
  }
}

class SecureSyncQueueStore implements SyncQueueStore {
  static const _legacyQueueKey = 'vidyalaya_sync_queue';
  static const _encryptionKey = 'vidyalaya_sync_queue_encryption_key';
  static const _secureStorage = FlutterSecureStorage();
  static final _cipher = AesGcm.with256bits();
  final String _queueKey;
  final String _cursorKey;
  final bool _allowLegacyMigration;

  SecureSyncQueueStore({required String scope, required bool allowLegacyMigration})
      : _queueKey = 'vidyalaya_sync_queue_$scope',
        _cursorKey = 'vidyalaya_sync_cursor_$scope',
        _allowLegacyMigration = allowLegacyMigration;

  Future<SecretKey> _secretKey() async {
    var encodedKey = await _secureStorage.read(key: _encryptionKey);
    if (encodedKey == null) {
      final key = List<int>.generate(32, (_) => Random.secure().nextInt(256));
      encodedKey = base64Encode(key);
      await _secureStorage.write(key: _encryptionKey, value: encodedKey);
    }
    return SecretKey(base64Decode(encodedKey));
  }

  Future<String> _encrypt(String value) async {
    final box = await _cipher.encrypt(utf8.encode(value), secretKey: await _secretKey());
    return base64Encode(box.concatenation());
  }

  Future<String> _decrypt(String value) async {
    final box = SecretBox.fromConcatenation(base64Decode(value), nonceLength: 12, macLength: 16);
    return utf8.decode(await _cipher.decrypt(box, secretKey: await _secretKey()));
  }

  @override
  Future<List<SyncOperation>> load() async {
    var raw = await _secureStorage.read(key: _queueKey);
    if (raw == null && _allowLegacyMigration) {
      final prefs = await SharedPreferences.getInstance();
      final legacyRaw = prefs.getString(_legacyQueueKey);
      if (legacyRaw != null && legacyRaw.isNotEmpty) {
        await save(_decodeOperations(legacyRaw));
        await prefs.remove(_legacyQueueKey);
        raw = await _secureStorage.read(key: _queueKey);
      }
    }
    if (raw == null || raw.isEmpty) return [];
    return _decodeOperations(await _decrypt(raw));
  }

  List<SyncOperation> _decodeOperations(String raw) => (jsonDecode(raw) as List<dynamic>)
      .map((item) => SyncOperation.fromJson(item as Map<String, dynamic>))
      .toList();

  @override
  Future<void> save(List<SyncOperation> operations) async {
    final encoded = jsonEncode(operations.map((op) => op.toJson()).toList());
    await _secureStorage.write(key: _queueKey, value: await _encrypt(encoded));
  }

  @override
  Future<String> loadCursor() async => await _secureStorage.read(key: _cursorKey) ?? '0';

  @override
  Future<void> saveCursor(String cursor) async => _secureStorage.write(key: _cursorKey, value: cursor);
}

class ApiSyncTransport implements SyncTransport {
  final VidyalayaApiClient apiClient;

  ApiSyncTransport(this.apiClient);

  @override
  Future<List<SyncOperationResult>> pushOperations(List<SyncOperation> operations) async {
    final payloadOps = operations.map((op) {
      return {
        'opId': op.opId,
        'entityType': op.type,
        'action': 'submit',
        'clientTimestamp': op.createdAt.toUtc().toIso8601String(),
        'payload': op.payload,
      };
    }).toList();

    final response = await apiClient.syncPush(
      clientVersion: '1.0.0',
      operations: payloadOps,
    );

    final results = (response['results'] as List<dynamic>?) ?? [];
    final syncResults = <SyncOperationResult>[];
    for (final item in results) {
      final map = item as Map<String, dynamic>;
      final status = (map['status'] as String? ?? '').toLowerCase();
      final opId = map['opId'] as String?;
      if (opId == null) continue;
      syncResults.add(SyncOperationResult(
        opId: opId,
        status: status,
        errorCode: map['errorCode'] as String?,
        errorMessage: map['errorMessage'] as String?,
      ));
    }
    return syncResults;
  }

  @override
  Future<SyncPullBatch> pullUpdates(String cursor) async {
    final seq = int.tryParse(cursor) ?? 0;
    final response = await apiClient.syncPull(cursor: seq);
    final items = (response['items'] as List<dynamic>? ?? const [])
        .whereType<Map>()
        .map((item) => Map<String, dynamic>.from(item))
        .toList();
    return SyncPullBatch(
      cursor: (response['nextCursor'] as num?)?.toInt().toString() ?? cursor,
      updates: items,
      hasMore: response['hasMore'] == true,
    );
  }
}

class AuthState {
  final bool isAuthenticated;
  final bool isDemoMode;
  final bool isLoading;
  final bool isRestoring;
  final String? role;
  final String? tenantId;
  final String? userId;
  final String? mobile;
  final String? identifier;
  final String? errorMessage;
  final String? mfaChallengeToken;
  final String? pendingMfaEmail;
  final bool mustChangePassword;
  final List<Map<String, dynamic>> memberships;
  final bool needsSchoolSelection;

  const AuthState({
    this.isAuthenticated = false,
    this.isDemoMode = false,
    this.isLoading = false,
    this.isRestoring = false,
    this.role,
    this.tenantId,
    this.userId,
    this.mobile,
    this.identifier,
    this.errorMessage,
    this.mfaChallengeToken,
    this.pendingMfaEmail,
    this.mustChangePassword = false,
    this.memberships = const [],
    this.needsSchoolSelection = false,
  });

  bool get isParent => role?.toLowerCase() == 'parent';
  bool get isTeacher => role?.toLowerCase() == 'teacher';
  bool get isSuperAdmin => role?.toLowerCase() == 'superadmin';
  bool get requiresMfa => mfaChallengeToken != null && mfaChallengeToken!.isNotEmpty;
  bool get isAdmin =>
      role != null &&
      (role!.toLowerCase() == 'schooladmin' ||
          role!.toLowerCase() == 'principal' ||
          role!.toLowerCase() == 'superadmin');

  AuthState copyWith({
    bool? isAuthenticated,
    bool? isDemoMode,
    bool? isLoading,
    bool? isRestoring,
    String? role,
    String? tenantId,
    String? userId,
    String? mobile,
    String? identifier,
    String? errorMessage,
    String? mfaChallengeToken,
    bool clearMfaChallenge = false,
    String? pendingMfaEmail,
    bool? mustChangePassword,
    List<Map<String, dynamic>>? memberships,
    bool? needsSchoolSelection,
  }) {
    return AuthState(
      isAuthenticated: isAuthenticated ?? this.isAuthenticated,
      isDemoMode: isDemoMode ?? this.isDemoMode,
      isLoading: isLoading ?? this.isLoading,
      isRestoring: isRestoring ?? this.isRestoring,
      role: role ?? this.role,
      tenantId: tenantId ?? this.tenantId,
      userId: userId ?? this.userId,
      mobile: mobile ?? this.mobile,
      identifier: identifier ?? this.identifier,
      errorMessage: errorMessage,
      mfaChallengeToken: clearMfaChallenge ? null : (mfaChallengeToken ?? this.mfaChallengeToken),
      pendingMfaEmail: clearMfaChallenge ? null : (pendingMfaEmail ?? this.pendingMfaEmail),
      mustChangePassword: mustChangePassword ?? this.mustChangePassword,
      memberships: memberships ?? this.memberships,
      needsSchoolSelection: needsSchoolSelection ?? this.needsSchoolSelection,
    );
  }
}

class AuthNotifier extends StateNotifier<AuthState> {
  static const Duration inactivityTimeout = Duration(minutes: 30);
  static const String _lastActiveKey = 'vidyalaya_last_active_ms';
  static const String _cachedAuthKey = 'vidyalaya_cached_auth_v1';

  final VidyalayaApiClient _apiClient;
  final TokenStorage _tokenStorage;
  DateTime? _lastActiveAt;
  DateTime? _lastPersistedAt;

  AuthNotifier(this._apiClient, this._tokenStorage) : super(const AuthState(isRestoring: true)) {
    _restoreSession();
  }

  String get _platformName =>
      !kIsWeb && defaultTargetPlatform == TargetPlatform.windows ? 'Windows' : 'Android';

  Future<void> recordActivity({bool force = false}) async {
    final now = DateTime.now();
    _lastActiveAt = now;
    if (!force &&
        _lastPersistedAt != null &&
        now.difference(_lastPersistedAt!) < const Duration(seconds: 30)) {
      return;
    }
    _lastPersistedAt = now;
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setInt(_lastActiveKey, now.millisecondsSinceEpoch);
    } catch (_) {
      // Best-effort persistence
    }
  }

  Future<Duration?> remainingSessionTime() async {
    var lastActive = _lastActiveAt;
    if (lastActive == null) {
      try {
        final prefs = await SharedPreferences.getInstance();
        final ms = prefs.getInt(_lastActiveKey);
        if (ms != null) {
          lastActive = DateTime.fromMillisecondsSinceEpoch(ms);
          _lastActiveAt = lastActive;
        }
      } catch (_) {
        return null;
      }
    }
    if (lastActive == null) return null;
    final elapsed = DateTime.now().difference(lastActive);
    final remaining = inactivityTimeout - elapsed;
    return remaining.isNegative ? Duration.zero : remaining;
  }

  Future<bool> isSessionIdleExpired() async {
    final remaining = await remainingSessionTime();
    return remaining != null && remaining == Duration.zero;
  }

  Future<void> _clearLastActive() async {
    _lastActiveAt = null;
    _lastPersistedAt = null;
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.remove(_lastActiveKey);
    } catch (_) {
      // Best-effort cleanup
    }
  }

  Future<void> _saveCachedAuth(AuthState auth) async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final payload = jsonEncode({
        'role': auth.role,
        'tenantId': auth.tenantId,
        'userId': auth.userId,
        'mobile': auth.mobile,
        'identifier': auth.identifier,
        'mustChangePassword': auth.mustChangePassword,
        'memberships': auth.memberships,
      });
      await prefs.setString(_cachedAuthKey, payload);
    } catch (_) {
      // Best-effort cache
    }
  }

  Future<AuthState?> _loadCachedAuth() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(_cachedAuthKey);
      if (raw == null || raw.isEmpty) return null;
      final map = jsonDecode(raw);
      if (map is! Map<String, dynamic>) return null;
      final membershipsRaw = map['memberships'] as List<dynamic>? ?? const [];
      return AuthState(
        isAuthenticated: true,
        isRestoring: false,
        role: map['role'] as String?,
        tenantId: map['tenantId']?.toString(),
        userId: map['userId']?.toString(),
        mobile: map['mobile'] as String?,
        identifier: map['identifier'] as String?,
        mustChangePassword: map['mustChangePassword'] == true,
        memberships: membershipsRaw.whereType<Map<String, dynamic>>().toList(),
      );
    } catch (_) {
      return null;
    }
  }

  Future<void> _clearCachedAuth() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.remove(_cachedAuthKey);
    } catch (_) {
      // Best-effort cleanup
    }
  }

  Future<void> _revalidateSessionInBackground() async {
    try {
      final me = await _apiClient.getMe();
      final memberships = await _fetchMembershipsSafe();
      await recordActivity(force: true);
      if (!mounted || state.isDemoMode || !state.isAuthenticated) return;
      final updated = state.copyWith(
        role: me['role'] as String?,
        tenantId: me['tenantId']?.toString(),
        userId: me['id']?.toString(),
        mobile: me['mobile'] as String?,
        identifier: (me['email'] as String?) ?? (me['mobile'] as String?),
        mustChangePassword: me['mustChangePassword'] == true,
        memberships: memberships,
      );
      state = updated;
      await _saveCachedAuth(updated);
    } catch (e) {
      final msg = e.toString();
      if (msg.contains('401') || msg.contains('Unauthorized')) {
        await logout();
      }
    }
  }

  Future<void> _restoreSession() async {
    try {
      final token = await _tokenStorage.getAccessToken();
      if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
      if (token == null || token.isEmpty) {
        await _clearCachedAuth();
        if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
        state = const AuthState(isRestoring: false);
        return;
      }

      if (await isSessionIdleExpired()) {
        if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
        await _tokenStorage.clearTokens();
        await _clearLastActive();
        await _clearCachedAuth();
        if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
        state = const AuthState(isRestoring: false);
        return;
      }

      final cached = await _loadCachedAuth();
      if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
      if (cached != null && cached.role != null) {
        state = cached;
        unawaited(_revalidateSessionInBackground());
        return;
      }

      final me = await _apiClient.getMe();
      final memberships = await _fetchMembershipsSafe();
      await recordActivity(force: true);
      if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
      final restored = AuthState(
        isAuthenticated: true,
        isRestoring: false,
        role: me['role'] as String?,
        tenantId: me['tenantId']?.toString(),
        userId: me['id']?.toString(),
        mobile: me['mobile'] as String?,
        identifier: (me['email'] as String?) ?? (me['mobile'] as String?),
        mustChangePassword: me['mustChangePassword'] == true,
        memberships: memberships,
      );
      state = restored;
      await _saveCachedAuth(restored);
    } catch (_) {
      if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
      try {
        await _tokenStorage.clearTokens();
      } catch (_) {
        // Ignore storage errors (e.g. missing plugin in widget tests)
      }
      await _clearCachedAuth();
      if (!mounted || !state.isRestoring || state.isAuthenticated || state.isDemoMode) return;
      state = const AuthState(isRestoring: false);
    }
  }

  Future<bool> parentLogin(String mobile, String pin) async {
    state = state.copyWith(isLoading: true, errorMessage: null);
    try {
      final res = await _apiClient.parentLogin(
        mobile: mobile.trim(),
        pin: pin.trim(),
        deviceName: '$_platformName Device',
        platform: _platformName,
      );
      await _saveTokenResponse(res, identifier: mobile.trim());
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: ApiErrorMapper.toUserMessage(e, fallback: 'Invalid mobile number or PIN.'),
      );
      return false;
    }
  }

  Future<bool> staffLogin(String email, String password) async {
    state = state.copyWith(isLoading: true, errorMessage: null, clearMfaChallenge: true);
    try {
      final res = await _apiClient.staffLogin(
        email: email.trim(),
        password: password,
        deviceName: '$_platformName Workstation',
        platform: _platformName,
      );
      if (res['mfaRequired'] == true) {
        final challenge = res['mfaChallengeToken'] as String?;
        if (challenge == null || challenge.isEmpty) {
          state = state.copyWith(isLoading: false, errorMessage: 'MFA challenge missing from server response.');
          return false;
        }
        state = state.copyWith(
          isLoading: false,
          mfaChallengeToken: challenge,
          pendingMfaEmail: email.trim(),
        );
        return false;
      }
      await _saveTokenResponse(res, identifier: email.trim());
      return true;
    } catch (e) {
      state = state.copyWith(isLoading: false, errorMessage: ApiErrorMapper.toUserMessage(e, fallback: 'Invalid email or password.'));
      return false;
    }
  }

  Future<bool> verifySuperAdminMfa(String masterPin) async {
    final challenge = state.mfaChallengeToken;
    if (challenge == null || challenge.isEmpty) return false;

    state = state.copyWith(isLoading: true, errorMessage: null);
    try {
      final res = await _apiClient.verifySuperAdminMfa(
        mfaChallengeToken: challenge,
        masterPin: masterPin.trim(),
        deviceName: '$_platformName Workstation',
        platform: _platformName,
      );
      await _saveTokenResponse(res, identifier: state.pendingMfaEmail ?? 'superadmin');
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: ApiErrorMapper.toUserMessage(e, fallback: 'Invalid Platform Master PIN.'),
      );
      return false;
    }
  }

  void cancelMfaChallenge() {
    state = state.copyWith(clearMfaChallenge: true, errorMessage: null);
  }

  Future<bool> changePassword(String currentPassword, String newPassword) async {
    state = state.copyWith(isLoading: true, errorMessage: null);
    try {
      await _apiClient.changePassword(
        currentPassword: currentPassword,
        newPassword: newPassword,
      );
      state = state.copyWith(isLoading: false, mustChangePassword: false);
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: ApiErrorMapper.toUserMessage(e, fallback: 'Unable to update password.'),
      );
      return false;
    }
  }

  Future<bool> changePin(String currentPin, String newPin) async {
    state = state.copyWith(isLoading: true, errorMessage: null);
    try {
      await _apiClient.changePin(
        currentPin: currentPin.trim(),
        newPin: newPin.trim(),
      );
      state = state.copyWith(isLoading: false, mustChangePassword: false);
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: ApiErrorMapper.toUserMessage(e, fallback: 'Unable to update PIN.'),
      );
      return false;
    }
  }

  Future<List<Map<String, dynamic>>> _fetchMembershipsSafe() async {
    try {
      final raw = await _apiClient.getMemberships();
      return raw.whereType<Map<String, dynamic>>().toList();
    } catch (_) {
      return const [];
    }
  }

  Future<bool> switchSchool(String targetTenantId) async {
    state = state.copyWith(isLoading: true, errorMessage: null);
    try {
      final res = await _apiClient.switchSchool(targetTenantId);
      await _saveTokenResponse(
        res,
        identifier: state.identifier ?? '',
        promptSchoolSelection: false,
      );
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        needsSchoolSelection: false,
        errorMessage: ApiErrorMapper.toUserMessage(e, fallback: 'Unable to switch school.'),
      );
      return false;
    }
  }

  void dismissSchoolSelection() {
    state = state.copyWith(needsSchoolSelection: false);
  }

  Future<void> _saveTokenResponse(
    Map<String, dynamic> res, {
    required String identifier,
    bool promptSchoolSelection = true,
  }) async {
    final accessToken = res['accessToken'] as String;
    final refreshToken = res['refreshToken'] as String;
    await _tokenStorage.saveTokens(accessToken: accessToken, refreshToken: refreshToken);

    String? role;
    String? tenantId;
    String? userId;
    String? mobile;
    try {
      final me = await _apiClient.getMe();
      role = me['role'] as String?;
      tenantId = me['tenantId']?.toString();
      userId = me['id']?.toString();
      mobile = me['mobile'] as String?;
    } catch (_) {
      // Fallback: decode role and user claims directly from JWT payload
      final claims = _decodeJwtPayload(accessToken);
      role = (claims['role'] ?? claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'])?.toString();
      tenantId = claims['tenant_id']?.toString();
      userId = (claims['sub'] ?? claims['nameid'])?.toString();
      mobile = claims['mobile']?.toString();
    }

    final memberships = await _fetchMembershipsSafe();
    await recordActivity(force: true);

    state = AuthState(
      isAuthenticated: true,
      isDemoMode: false,
      isLoading: false,
      role: role,
      tenantId: tenantId,
      userId: userId,
      mobile: mobile,
      identifier: identifier,
      mustChangePassword: res['mustChangePassword'] == true,
      memberships: memberships,
      needsSchoolSelection: promptSchoolSelection && memberships.length > 1,
    );
    await _saveCachedAuth(state);
  }

  Map<String, dynamic> _decodeJwtPayload(String token) {
    try {
      final parts = token.split('.');
      if (parts.length != 3) return const {};
      final normalized = base64Url.normalize(parts[1]);
      final decoded = utf8.decode(base64Url.decode(normalized));
      final map = jsonDecode(decoded);
      return map is Map<String, dynamic> ? map : const {};
    } catch (_) {
      return const {};
    }
  }

  void enterDemoMode({String role = 'SchoolAdmin'}) {
    if (!kDebugMode) return;
    unawaited(recordActivity(force: true));
    state = AuthState(
      isAuthenticated: true,
      isDemoMode: true,
      role: role,
      identifier: 'demo@dpsbokaro.com',
    );
  }

  Future<void> logout({String? reason}) async {
    await _tokenStorage.clearTokens();
    await _clearLastActive();
    await _clearCachedAuth();
    state = AuthState(errorMessage: reason);
  }
}

class LocaleNotifier extends StateNotifier<Locale> {
  static const _localeKey = 'vidyalaya_locale';

  LocaleNotifier() : super(const Locale('en', 'US')) {
    _load();
  }

  Future<void> _load() async {
    final prefs = await SharedPreferences.getInstance();
    final code = prefs.getString(_localeKey);
    if (code == 'hi') {
      state = const Locale('hi', 'IN');
    }
  }

  Future<void> setLanguageCode(String code) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_localeKey, code);
    state = code == 'hi' ? const Locale('hi', 'IN') : const Locale('en', 'US');
  }
}

final tokenStorageProvider = Provider<TokenStorage>((ref) => SecureTokenStorage());

final Provider<VidyalayaApiClient> apiClientProvider = Provider<VidyalayaApiClient>((ref) {
  final storage = ref.watch(tokenStorageProvider);
  return VidyalayaApiClient(
    baseUrl: resolveDefaultApiBaseUrl(),
    tokenStorage: storage,
    onSessionExpired: () {
      final authState = ref.read(authProvider);
      if (authState.isAuthenticated) {
        unawaited(
          ref.read(authProvider.notifier).logout(
                reason: 'Your session expired. Please sign in again.',
              ),
        );
      }
    },
  );
});

final StateNotifierProvider<AuthNotifier, AuthState> authProvider = StateNotifierProvider<AuthNotifier, AuthState>((ref) {
  final apiClient = ref.watch(apiClientProvider);
  final storage = ref.watch(tokenStorageProvider);
  return AuthNotifier(apiClient, storage);
});

final localeProvider = StateNotifierProvider<LocaleNotifier, Locale>((ref) => LocaleNotifier());

class ThemeModeNotifier extends StateNotifier<ThemeMode> {
  static const _themeKey = 'vidyalaya_theme_mode';

  ThemeModeNotifier() : super(ThemeMode.light) {
    _load();
  }

  Future<void> _load() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_themeKey);
    if (raw == 'dark') {
      state = ThemeMode.dark;
    } else if (raw == 'system') {
      state = ThemeMode.system;
    }
  }

  Future<void> toggle() async {
    final next = state == ThemeMode.dark ? ThemeMode.light : ThemeMode.dark;
    state = next;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_themeKey, next == ThemeMode.dark ? 'dark' : 'light');
  }
}

final themeModeProvider = StateNotifierProvider<ThemeModeNotifier, ThemeMode>((ref) => ThemeModeNotifier());

final syncManagerProvider = Provider<OfflineSyncManager>((ref) {
  final apiClient = ref.watch(apiClientProvider);
  final auth = ref.watch(authProvider);
  final scope = '${auth.tenantId ?? 'anonymous'}_${auth.userId ?? 'anonymous'}';
  final manager = OfflineSyncManager(
    ApiSyncTransport(apiClient),
    pullEnabled: auth.isTeacher || auth.isAdmin,
    store: SecureSyncQueueStore(
      scope: scope,
      allowLegacyMigration: auth.isAuthenticated,
    ),
  );
  manager.initialize();
  ref.onDispose(manager.dispose);
  return manager;
});

final pendingSyncCountProvider = StreamProvider<int>((ref) {
  final manager = ref.watch(syncManagerProvider);
  return manager.pendingCountStream;
});

final pulledSyncUpdatesProvider = StreamProvider<List<Map<String, dynamic>>>((ref) {
  final manager = ref.watch(syncManagerProvider);
  return manager.pulledUpdatesStream;
});

String childIdOf(Map<String, dynamic> child) =>
    (child['studentId'] ?? child['id'] ?? '').toString();

String childNameOf(Map<String, dynamic> child) {
  final full = child['fullName']?.toString().trim() ?? '';
  if (full.isNotEmpty) return full;
  final combined = '${child['firstName'] ?? ''} ${child['lastName'] ?? ''}'.trim();
  return combined.isNotEmpty ? combined : 'Student';
}

String childClassLabelOf(Map<String, dynamic> child) {
  final className = child['className']?.toString().trim() ?? '';
  final sectionName = child['sectionName']?.toString().trim() ?? '';
  if (className.isNotEmpty && sectionName.isNotEmpty) {
    return '$className - $sectionName';
  }
  if (className.isNotEmpty) return className;
  final adm = child['admissionNumber']?.toString().trim() ?? '';
  return adm.isNotEmpty ? '${childNameOf(child)} ($adm)' : childNameOf(child);
}

Map<String, dynamic>? resolveSelectedChild(
  List<Map<String, dynamic>> children,
  String? selectedChildId,
) {
  if (children.isEmpty) return null;
  if (selectedChildId != null && selectedChildId.isNotEmpty) {
    for (final child in children) {
      if (childIdOf(child) == selectedChildId) {
        return child;
      }
    }
  }
  return children.first;
}

final selectedChildIdProvider = StateProvider<String?>((ref) {
  ref.watch(authProvider.select((a) => '${a.isAuthenticated}:${a.userId}:${a.isDemoMode}'));
  return null;
});

final linkedChildrenProvider = FutureProvider<List<Map<String, dynamic>>>((ref) async {
  final auth = ref.watch(authProvider);
  if (!auth.isAuthenticated || !auth.isParent) return const [];

  if (auth.isDemoMode) {
    return const [
      {
        'studentId': '01918342-1234-7000-8000-000000000040',
        'id': '01918342-1234-7000-8000-000000000040',
        'fullName': 'Aarav Sharma',
        'firstName': 'Aarav',
        'lastName': 'Sharma',
        'admissionNumber': 'ADM-2026-001',
        'className': 'Class 10',
        'sectionName': 'A',
        'sectionId': '01918342-1234-7000-8000-000000000004',
        'rollNumber': '1',
      },
      {
        'studentId': '01918342-1234-7000-9500-000000000002',
        'id': '01918342-1234-7000-9500-000000000002',
        'fullName': 'Ananya Sharma',
        'firstName': 'Ananya',
        'lastName': 'Sharma',
        'admissionNumber': 'ADM-2026-142',
        'className': 'Class 6',
        'sectionName': 'B',
        'sectionId': '01918342-1234-7000-8000-000000000012',
        'rollNumber': '14',
      },
    ];
  }

  final mobile = auth.mobile ?? '';
  final api = ref.read(apiClientProvider);
  final raw = await api.getLinkedChildren(mobile);
  return raw.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
});
