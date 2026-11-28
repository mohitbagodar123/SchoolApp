import 'package:dio/dio.dart';
import 'auth_interceptor.dart';

class VidyalayaApiClient {
  final Dio dio;

  VidyalayaApiClient({
    required String baseUrl,
    required TokenStorage tokenStorage,
    void Function()? onSessionExpired,
  }) : dio = Dio(BaseOptions(
          baseUrl: baseUrl,
          connectTimeout: const Duration(seconds: 15),
          receiveTimeout: const Duration(seconds: 15),
          headers: {'Content-Type': 'application/json'},
        )) {
    dio.interceptors.add(AuthInterceptor(
      dio: dio,
      tokenStorage: tokenStorage,
      onSessionExpired: onSessionExpired,
    ));
  }

  // Auth Endpoints
  Future<Map<String, dynamic>> requestOtp(String mobile) async {
    final response = await dio.post('/api/v1/auth/otp/request', data: {'mobile': mobile});
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> verifyOtp({
    required String mobile,
    required String otp,
    required String deviceName,
    required String platform,
  }) async {
    final response = await dio.post('/api/v1/auth/otp/verify', data: {
      'mobile': mobile,
      'otp': otp,
      'deviceName': deviceName,
      'platform': platform,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> staffLogin({
    required String email,
    required String password,
    required String deviceName,
    required String platform,
  }) async {
    final response = await dio.post('/api/v1/auth/staff/login', data: {
      'email': email,
      'password': password,
      'deviceName': deviceName,
      'platform': platform,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> switchSchool(String targetTenantId) async {
    final response = await dio.post('/api/v1/auth/switch-school', data: {
      'targetTenantId': targetTenantId,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getMe() async {
    final response = await dio.get('/api/v1/me');
    return response.data as Map<String, dynamic>;
  }

  // Students & Records
  Future<List<dynamic>> searchStudents({String? query, String? classId, String? sectionId}) async {
    final response = await dio.get('/api/v1/students/search', queryParameters: {
      if (query != null && query.isNotEmpty) 'q': query,
      if (classId != null) 'classId': classId,
      if (sectionId != null) 'sectionId': sectionId,
    });
    return response.data as List<dynamic>;
  }
}
