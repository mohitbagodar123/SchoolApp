import 'package:dio/dio.dart';

enum ApiErrorCategory {
  validation,
  conflict,
  unauthorized,
  forbidden,
  notFound,
  rateLimited,
  network,
  server,
  unknown,
}

class ApiErrorInfo {
  final ApiErrorCategory category;
  final String message;
  final int? statusCode;
  final String? code;
  final Map<String, List<String>> fieldErrors;
  final bool isRetryable;

  const ApiErrorInfo({
    required this.category,
    required this.message,
    this.statusCode,
    this.code,
    this.fieldErrors = const {},
    this.isRetryable = false,
  });
}

/// Translates low-level network, HTTP, and runtime exceptions into structured
/// [ApiErrorInfo] and concise user-friendly messages without leaking stack traces.
class ApiErrorMapper {
  static String toUserMessage(
    Object error, {
    String fallback = 'Something went wrong. Please try again.',
  }) {
    return toErrorInfo(error, fallback: fallback).message;
  }

  static ApiErrorInfo toErrorInfo(
    Object error, {
    String fallback = 'Something went wrong. Please try again.',
  }) {
    if (error is ApiErrorInfo) return error;

    if (error is DioException) {
      return switch (error.type) {
        DioExceptionType.connectionTimeout ||
        DioExceptionType.sendTimeout ||
        DioExceptionType.receiveTimeout =>
          const ApiErrorInfo(
            category: ApiErrorCategory.network,
            message: 'The server is taking too long to respond. Please check your connection and try again.',
            isRetryable: true,
          ),
        DioExceptionType.connectionError => const ApiErrorInfo(
            category: ApiErrorCategory.network,
            message: 'Unable to connect to the server. Please check your internet connection.',
            isRetryable: true,
          ),
        DioExceptionType.cancel => const ApiErrorInfo(
            category: ApiErrorCategory.network,
            message: 'The request was cancelled.',
            isRetryable: true,
          ),
        DioExceptionType.badCertificate => const ApiErrorInfo(
            category: ApiErrorCategory.network,
            message: 'Secure connection failed. Please try again later.',
            isRetryable: true,
          ),
        DioExceptionType.badResponse => _mapHttpResponse(error.response, fallback),
        _ => const ApiErrorInfo(
            category: ApiErrorCategory.network,
            message: 'Network error occurred. Please check your internet connection and try again.',
            isRetryable: true,
          ),
      };
    }

    if (error is FormatException) {
      return const ApiErrorInfo(
        category: ApiErrorCategory.server,
        message: 'Received unexpected data from the server. Please try again.',
        isRetryable: true,
      );
    }

    return ApiErrorInfo(
      category: ApiErrorCategory.unknown,
      message: fallback,
      isRetryable: true,
    );
  }

  static ApiErrorInfo _mapHttpResponse(Response<dynamic>? response, String fallback) {
    final statusCode = response?.statusCode ?? 0;
    final data = response?.data;
    final code = _extractSafeCode(data);
    final fieldErrors = _extractFieldErrors(data);

    // Never surface raw server internals for 5xx errors
    if (statusCode >= 500) {
      return ApiErrorInfo(
        category: ApiErrorCategory.server,
        statusCode: statusCode,
        code: code,
        message: 'Something went wrong on our side. Please try again in a moment.',
        isRetryable: true,
      );
    }

    if (statusCode == 401) {
      return ApiErrorInfo(
        category: ApiErrorCategory.unauthorized,
        statusCode: statusCode,
        code: code,
        message: 'Invalid credentials or your session has expired. Please sign in again.',
      );
    }
    if (statusCode == 403) {
      return ApiErrorInfo(
        category: ApiErrorCategory.forbidden,
        statusCode: statusCode,
        code: code,
        message: 'You do not have permission to perform this action.',
      );
    }
    if (statusCode == 429) {
      return ApiErrorInfo(
        category: ApiErrorCategory.rateLimited,
        statusCode: statusCode,
        code: code,
        message: 'Too many attempts. Please wait a minute and try again.',
        isRetryable: true,
      );
    }

    final detail = _extractSafeMessage(data);
    final firstFieldError = fieldErrors.values.expand((e) => e).firstOrNull;
    final resolvedMessage = (detail != null && detail.isNotEmpty)
        ? detail
        : (firstFieldError != null && firstFieldError.isNotEmpty)
            ? firstFieldError
            : switch (statusCode) {
                400 || 422 => 'Please check the entered details and try again.',
                404 => 'The requested record could not be found.',
                409 => 'This conflicts with an existing record. Please refresh and try again.',
                _ => fallback,
              };

    final category = switch (statusCode) {
      400 || 422 => ApiErrorCategory.validation,
      404 => ApiErrorCategory.notFound,
      409 => ApiErrorCategory.conflict,
      _ => ApiErrorCategory.unknown,
    };

    return ApiErrorInfo(
      category: category,
      statusCode: statusCode,
      code: code,
      fieldErrors: fieldErrors,
      message: resolvedMessage,
      isRetryable: statusCode == 0 || statusCode >= 500,
    );
  }

  static const _genericProblemTitles = <String>{
    'bad request',
    'not found',
    'conflict',
    'unprocessable entity',
    'one or more validation errors occurred.',
    'an error occurred while processing your request.',
  };

  static String? _extractSafeMessage(dynamic data) {
    if (data is Map) {
      final raw = (data['detail'] ?? data['message'] ?? data['title'])?.toString().trim();
      if (raw != null &&
          raw.isNotEmpty &&
          raw.length <= 180 &&
          !_genericProblemTitles.contains(raw.toLowerCase()) &&
          !raw.contains('Exception') &&
          !raw.contains('Npgsql') &&
          !raw.contains('Microsoft.') &&
          !raw.contains('System.') &&
          !raw.contains(' at ')) {
        return raw;
      }
    }
    return null;
  }

  static String? _extractSafeCode(dynamic data) {
    if (data is Map) {
      final raw = (data['code'] ?? data['errorCode'])?.toString().trim();
      if (raw != null && raw.isNotEmpty && raw.length <= 48 && RegExp(r'^[A-Za-z0-9_.-]+$').hasMatch(raw)) {
        return raw;
      }
    }
    return null;
  }

  static Map<String, List<String>> _extractFieldErrors(dynamic data) {
    if (data is! Map || data['errors'] is! Map) return const {};
    final rawErrors = data['errors'] as Map;
    final result = <String, List<String>>{};
    for (final entry in rawErrors.entries) {
      final key = entry.key.toString();
      final val = entry.value;
      if (val is List) {
        final msgs = val
            .map((e) => e.toString().trim())
            .where((s) => s.isNotEmpty && !s.contains('Exception') && s.length <= 180)
            .toList();
        if (msgs.isNotEmpty) result[key] = msgs;
      } else if (val != null) {
        final s = val.toString().trim();
        if (s.isNotEmpty && !s.contains('Exception') && s.length <= 180) {
          result[key] = [s];
        }
      }
    }
    return result;
  }
}
