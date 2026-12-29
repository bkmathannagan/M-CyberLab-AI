import 'dart:io';

import 'package:dio/dio.dart';

/// Normalized API and connectivity error surfaced to presentation layers.
class ApiException implements Exception {
  const ApiException({
    required this.message,
    this.statusCode,
    this.errorCode,
    this.isOffline = false,
  });

  final String message;
  final int? statusCode;
  final String? errorCode;
  final bool isOffline;

  bool get isUnauthorized => statusCode == 401;
  bool get isForbidden => statusCode == 403;

  factory ApiException.fromDio(DioException error) {
    if (_isOfflineError(error)) {
      return const ApiException(
        message: 'No internet connection or server unreachable. Please check your network and try again.',
        errorCode: 'offline',
        isOffline: true,
      );
    }

    final statusCode = error.response?.statusCode;
    final data = error.response?.data;

    if (data is Map<String, dynamic>) {
      final errors = data['errors'];
      if (errors is Map && errors.isNotEmpty) {
        final firstValue = errors.values.first;
        if (firstValue is List && firstValue.isNotEmpty) {
          return ApiException(
            message: firstValue.first.toString(),
            statusCode: statusCode,
            errorCode: data['title']?.toString(),
          );
        }
      }

      final detail = data['detail']?.toString();
      final title = data['title']?.toString();
      if (detail != null && detail.isNotEmpty) {
        return ApiException(
          message: detail,
          statusCode: statusCode,
          errorCode: title,
        );
      }
      if (title != null && title.isNotEmpty) {
        return ApiException(
          message: title,
          statusCode: statusCode,
          errorCode: title,
        );
      }
    }

    return ApiException(
      message: error.message ?? 'Unexpected network error occurred.',
      statusCode: statusCode,
    );
  }

  static bool _isOfflineError(DioException error) {
    return error.type == DioExceptionType.connectionError ||
        error.type == DioExceptionType.connectionTimeout ||
        error.type == DioExceptionType.receiveTimeout ||
        error.type == DioExceptionType.sendTimeout ||
        error.error is SocketException;
  }

  @override
  String toString() => 'ApiException(statusCode: $statusCode, isOffline: $isOffline, message: $message)';
}
