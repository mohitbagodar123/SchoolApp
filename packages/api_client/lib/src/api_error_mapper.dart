import 'package:dio/dio.dart';

/// Translates low-level network, HTTP, and runtime exceptions into concise,
/// user-friendly messages without leaking stack traces or technical internals.
class ApiErrorMapper {
  static String toUserMessage(Object error, {String fallback = 'Something went wrong. Please try again.'}) {
    if (error is DioException) {
      switch (error.type) {
        case DioExceptionType.connectionTimeout:
        case DioExceptionType.sendTimeout:
        case DioExceptionType.receiveTimeout:
          return 'The server is taking too long to respond. Please check your connection and try again.';
        case DioExceptionType.connectionError:
          return 'Unable to connect to the server. Please check your internet connection.';
        case DioExceptionType.cancel:
          return 'The request was cancelled.';
        case DioExceptionType.badCertificate:
          return 'Secure connection failed. Please try again later.';
        case DioExceptionType.badResponse:
          return _mapHttpResponse(error.response, fallback);
        default:
          return 'Network error occurred. Please check your internet connection and try again.';
      }
    }

    if (error is FormatException) {
      return 'Received unexpected data from the server. Please try again.';
    }

    return fallback;
  }

  static String _mapHttpResponse(Response<dynamic>? response, String fallback) {
    final statusCode = response?.statusCode ?? 0;
    final data = response?.data;

    // Never surface raw server internals for 5xx errors
    if (statusCode >= 500) {
      return 'Something went wrong on our side. Please try again in a moment.';
    }

    if (statusCode == 401) {
      return 'Invalid credentials or your session has expired. Please sign in again.';
    }
    if (statusCode == 403) {
      return 'You do not have permission to perform this action.';
    }
    if (statusCode == 429) {
      return 'Too many attempts. Please wait a minute and try again.';
    }

    final detail = _extractSafeMessage(data);
    if (detail != null && detail.isNotEmpty) {
      return detail;
    }

    return switch (statusCode) {
      400 || 422 => 'Please check the entered details and try again.',
      404 => 'The requested record could not be found.',
      409 => 'This conflicts with an existing record. Please refresh and try again.',
      _ => fallback,
    };
  }

  static String? _extractSafeMessage(dynamic data) {
    if (data is Map) {
      final raw = (data['detail'] ?? data['message'] ?? data['title'])?.toString().trim();
      if (raw != null && raw.isNotEmpty && !raw.contains('Exception') && raw.length <= 180) {
        return raw;
      }
    }
    return null;
  }
}
