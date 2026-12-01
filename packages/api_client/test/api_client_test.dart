import 'package:api_client/api_client.dart';
import 'package:dio/dio.dart';
import 'package:test/test.dart';

class _FakeTokenStorage implements TokenStorage {
  String? access;
  String? refresh;

  @override
  Future<void> clearTokens() async {
    access = null;
    refresh = null;
  }

  @override
  Future<String?> getAccessToken() async => access;

  @override
  Future<String?> getRefreshToken() async => refresh;

  @override
  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {
    access = accessToken;
    refresh = refreshToken;
  }
}

void main() {
  test('VidyalayaApiClient staffLogin targets /api/v1/auth/staff/login', () async {
    final storage = _FakeTokenStorage();
    final client = VidyalayaApiClient(baseUrl: 'https://example.local', tokenStorage: storage);
    RequestOptions? captured;

    client.dio.interceptors.insert(
      0,
      InterceptorsWrapper(
        onRequest: (options, handler) {
          captured = options;
          handler.resolve(
            Response(
              requestOptions: options,
              statusCode: 200,
              data: {'accessToken': 'a', 'refreshToken': 'r', 'expiresInSeconds': 900},
            ),
          );
        },
      ),
    );

    final res = await client.staffLogin(
      email: 'teacher@school.in',
      password: 'secret',
      deviceName: 'Pixel',
      platform: 'Android',
    );

    expect(captured?.path, equals('/api/v1/auth/staff/login'));
    expect(res['accessToken'], equals('a'));
  });
}
