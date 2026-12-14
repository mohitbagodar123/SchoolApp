import 'package:dio/dio.dart';

abstract class TokenStorage {
  Future<String?> getAccessToken();
  Future<String?> getRefreshToken();
  Future<void> saveTokens({required String accessToken, required String refreshToken});
  Future<void> clearTokens();
}

class AuthInterceptor extends QueuedInterceptor {
  final Dio _dio;
  final TokenStorage _tokenStorage;
  final void Function()? onSessionExpired;

  AuthInterceptor({
    required Dio dio,
    required TokenStorage tokenStorage,
    this.onSessionExpired,
  })  : _dio = dio,
        _tokenStorage = tokenStorage;

  @override
  Future<void> onRequest(RequestOptions options, RequestInterceptorHandler handler) async {
    // Skip auth header for unauthenticated login endpoints.
    final path = options.path;
    if (path.contains('/api/v1/auth/parent/login') ||
        path.contains('/api/v1/auth/staff/login') ||
        path.contains('/api/v1/auth/refresh')) {
      return handler.next(options);
    }

    final token = await _tokenStorage.getAccessToken();
    if (token != null && token.isNotEmpty) {
      options.headers['Authorization'] = 'Bearer $token';
    }

    return handler.next(options);
  }

  @override
  Future<void> onError(DioException err, ErrorInterceptorHandler handler) async {
    final path = err.requestOptions.path;
    final isAuthEndpoint = path.contains('/api/v1/auth/parent/login') ||
        path.contains('/api/v1/auth/staff/login') ||
        path.contains('/api/v1/auth/mfa/verify') ||
        path.contains('/api/v1/auth/refresh');

    if (err.response?.statusCode == 401 && !isAuthEndpoint) {
      final refreshToken = await _tokenStorage.getRefreshToken();
      if (refreshToken != null && refreshToken.isNotEmpty) {
        try {
          // Attempt token refresh per AUTH-006
          final refreshResponse = await _dio.post(
            '/api/v1/auth/refresh',
            data: {'refreshToken': refreshToken},
            options: Options(headers: {'Authorization': null}),
          );

          if (refreshResponse.statusCode == 200) {
            final data = refreshResponse.data as Map<String, dynamic>;
            final newAccess = data['accessToken'] as String;
            final newRefresh = data['refreshToken'] as String;

            await _tokenStorage.saveTokens(accessToken: newAccess, refreshToken: newRefresh);

            // Retry original request with new token
            final originalOptions = err.requestOptions;
            originalOptions.headers['Authorization'] = 'Bearer $newAccess';

            final retryResponse = await _dio.fetch(originalOptions);
            return handler.resolve(retryResponse);
          }
        } catch (_) {
          // Token refresh failed or revoked per AUTH-005
          await _tokenStorage.clearTokens();
          onSessionExpired?.call();
        }
      } else {
        await _tokenStorage.clearTokens();
        onSessionExpired?.call();
      }
    }

    return handler.next(err);
  }
}
