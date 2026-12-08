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
  Future<void> saveTokens(
      {required String accessToken, required String refreshToken}) async {
    access = accessToken;
    refresh = refreshToken;
  }
}

void main() {
  test('VidyalayaApiClient staffLogin targets /api/v1/auth/staff/login',
      () async {
    final storage = _FakeTokenStorage();
    final client = VidyalayaApiClient(
        baseUrl: 'https://example.local', tokenStorage: storage);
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
              data: {
                'accessToken': 'a',
                'refreshToken': 'r',
                'expiresInSeconds': 900
              },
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

  test('downloadImportTemplateBytes requests the selected CSV template',
      () async {
    final client = VidyalayaApiClient(
      baseUrl: 'https://example.local',
      tokenStorage: _FakeTokenStorage(),
    );
    RequestOptions? captured;

    client.dio.interceptors.insert(
      0,
      InterceptorsWrapper(
        onRequest: (options, handler) {
          captured = options;
          handler.resolve(
            Response<List<int>>(
              requestOptions: options,
              statusCode: 200,
              data: [65, 44, 66],
            ),
          );
        },
      ),
    );

    final bytes = await client.downloadImportTemplateBytes('students');

    expect(captured?.path,
        equals('/api/v1/schools/current/imports/templates/students'));
    expect(captured?.responseType, equals(ResponseType.bytes));
    expect(bytes, equals([65, 44, 66]));
  });

  test('issueStudentCertificate posts the issue details', () async {
    final client = VidyalayaApiClient(
      baseUrl: 'https://example.local',
      tokenStorage: _FakeTokenStorage(),
    );
    RequestOptions? captured;
    client.dio.interceptors.insert(
      0,
      InterceptorsWrapper(
        onRequest: (options, handler) {
          captured = options;
          handler.resolve(Response(
            requestOptions: options,
            statusCode: 201,
            data: {'id': 'issuance-1'},
          ));
        },
      ),
    );

    final result = await client.issueStudentCertificate(
      'student-1',
      type: 'Bonafide',
      className: 'Class 8-A',
      details: 'Scholarship application',
      operationId: '0191a15e-7b5a-7cc4-8b81-029f87567c60',
      academicYear: '2026-27',
      language: 'en',
    );

    expect(captured?.path,
        equals('/api/v1/records/certificates/students/student-1/issue'));
    expect(captured?.data, containsPair('type', 'Bonafide'));
    expect(captured?.data, containsPair('details', 'Scholarship application'));
    expect(result['id'], equals('issuance-1'));
  });
}
