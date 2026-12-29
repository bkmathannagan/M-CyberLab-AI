import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:cyberlab_ai_mobile/core/network/api_exception.dart';

void main() {
  group('ApiException.fromDio network and error handling', () {
    test('maps connectionError and SocketException to offline ApiException', () {
      final req = RequestOptions(path: '/v1/dashboard');

      final connErr = ApiException.fromDio(
        DioException(requestOptions: req, type: DioExceptionType.connectionError),
      );
      expect(connErr.isOffline, isTrue);
      expect(connErr.errorCode, equals('offline'));
      expect(connErr.message.toLowerCase(), contains('connection'));

      final socketErr = ApiException.fromDio(
        DioException(
          requestOptions: req,
          type: DioExceptionType.unknown,
          error: const SocketException('Network is unreachable'),
        ),
      );
      expect(socketErr.isOffline, isTrue);
    });

    test('maps timeouts to offline ApiException', () {
      final req = RequestOptions(path: '/v1/auth/login');
      final timeoutErr = ApiException.fromDio(
        DioException(requestOptions: req, type: DioExceptionType.connectionTimeout),
      );

      expect(timeoutErr.isOffline, isTrue);
    });

    test('extracts ProblemDetails detail and status code for HTTP errors', () {
      final req = RequestOptions(path: '/v1/auth/login');
      final httpErr = ApiException.fromDio(
        DioException(
          requestOptions: req,
          type: DioExceptionType.badResponse,
          response: Response(
            requestOptions: req,
            statusCode: 401,
            data: {
              'title': 'invalid_credentials',
              'status': 401,
              'detail': 'Invalid email or password.',
            },
          ),
        ),
      );

      expect(httpErr.isOffline, isFalse);
      expect(httpErr.isUnauthorized, isTrue);
      expect(httpErr.statusCode, equals(401));
      expect(httpErr.message, equals('Invalid email or password.'));
    });
  });
}
