import 'package:api_client/api_client.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:school_app/core/state/app_providers.dart';
import 'package:school_app/core/widgets/inactivity_monitor.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeTokenStorage implements TokenStorage {
  String? accessToken = 'fake-access';
  String? refreshToken = 'fake-refresh';
  bool cleared = false;

  @override
  Future<void> clearTokens() async {
    accessToken = null;
    refreshToken = null;
    cleared = true;
  }

  @override
  Future<String?> getAccessToken() async => accessToken;

  @override
  Future<String?> getRefreshToken() async => refreshToken;

  @override
  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {
    this.accessToken = accessToken;
    this.refreshToken = refreshToken;
    cleared = false;
  }
}

void main() {
  test('AuthNotifier clears expired session on startup when idle >= 30 minutes', () async {
    final expiredAt = DateTime.now()
        .subtract(const Duration(minutes: 31))
        .millisecondsSinceEpoch;
    SharedPreferences.setMockInitialValues({
      'vidyalaya_last_active_ms': expiredAt,
    });

    final storage = _FakeTokenStorage();
    final api = VidyalayaApiClient(
      baseUrl: 'http://localhost:5000',
      tokenStorage: storage,
    );

    final notifier = AuthNotifier(api, storage);
    await Future<void>.delayed(const Duration(milliseconds: 50));

    expect(storage.cleared, isTrue);
    expect(notifier.state.isAuthenticated, isFalse);
  });

  testWidgets('InactivityMonitor logs out after 30 minutes and resets on tap', (tester) async {
    SharedPreferences.setMockInitialValues({});
    final storage = _FakeTokenStorage();
    final api = VidyalayaApiClient(
      baseUrl: 'http://localhost:5000',
      tokenStorage: storage,
    );
    final container = ProviderContainer(
      overrides: [
        tokenStorageProvider.overrideWithValue(storage),
        apiClientProvider.overrideWithValue(api),
      ],
    );
    addTearDown(container.dispose);

    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const MaterialApp(
          home: InactivityMonitor(
            child: Scaffold(body: Center(child: Text('Active Workspace'))),
          ),
        ),
      ),
    );

    container.read(authProvider.notifier).enterDemoMode();
    await tester.pump();
    expect(container.read(authProvider).isAuthenticated, isTrue);

    // Advance 20 minutes and tap to reset the 30-minute timer
    await tester.pump(const Duration(minutes: 20));
    expect(container.read(authProvider).isAuthenticated, isTrue);

    await tester.tap(find.text('Active Workspace'));
    await tester.pump();

    // Advance another 20 minutes (40 total, 20 since last tap) -> still logged in
    await tester.pump(const Duration(minutes: 20));
    expect(container.read(authProvider).isAuthenticated, isTrue);

    // Advance remaining 10+ minutes without activity -> logged out
    await tester.pump(const Duration(minutes: 11));
    await tester.pump();
    expect(container.read(authProvider).isAuthenticated, isFalse);
    expect(container.read(authProvider).errorMessage, contains('30 minutes'));
  });
}
