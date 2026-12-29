import 'dart:async';

import 'package:dio/dio.dart';

import '../config/app_config.dart';
import '../storage/secure_token_storage.dart';

/// Holds the short-lived JWT access token strictly in memory (never written to disk).
class AccessTokenStore {
  String? _accessToken;

  String? get token => _accessToken;

  void setToken(String? token) {
    _accessToken = token;
  }

  void clear() {
    _accessToken = null;
  }
}

/// Dio interceptor that attaches mobile headers & Bearer JWT, performs single-flight
/// refresh token rotation on 401 responses, and triggers session expiration callbacks.
class AuthInterceptor extends Interceptor {
  AuthInterceptor({
    required this.dio,
    required this.refreshDio,
    required this.accessTokenStore,
    required this.tokenStorage,
    this.onSessionExpired,
  });

  final Dio dio;
  final Dio refreshDio;
  final AccessTokenStore accessTokenStore;
  final TokenStorage tokenStorage;
  final void Function()? onSessionExpired;

  Completer<String?>? _refreshCompleter;

  static const _retryFlagKey = '_cyberlab_retried';

  @override
  void onRequest(RequestOptions options, RequestInterceptorHandler handler) {
    options.headers['X-Client-Type'] = 'mobile';
    options.headers['Accept'] = 'application/json';

    final token = accessTokenStore.token;
    if (token != null && token.isNotEmpty) {
      options.headers['Authorization'] = 'Bearer $token';
    }

    handler.next(options);
  }

  @override
  Future<void> onError(DioException err, ErrorInterceptorHandler handler) async {
    final statusCode = err.response?.statusCode;
    final path = err.requestOptions.path;
    final alreadyRetried = err.requestOptions.extra[_retryFlagKey] == true;

    final isAuthEndpoint = path.contains('/v1/auth/login') ||
        path.contains('/v1/auth/register') ||
        path.contains('/v1/auth/refresh') ||
        path.contains('/v1/auth/logout');

    if (statusCode == 401 && !alreadyRetried && !isAuthEndpoint) {
      final newAccessToken = await _refreshAccessTokenSingleFlight();
      if (newAccessToken != null && newAccessToken.isNotEmpty) {
        final retryOptions = err.requestOptions;
        retryOptions.extra[_retryFlagKey] = true;
        retryOptions.headers['Authorization'] = 'Bearer $newAccessToken';

        try {
          final response = await dio.fetch<dynamic>(retryOptions);
          handler.resolve(response);
          return;
        } on DioException catch (retryError) {
          handler.next(retryError);
          return;
        }
      }

      accessTokenStore.clear();
      await tokenStorage.clearRefreshToken();
      onSessionExpired?.call();
    }

    handler.next(err);
  }

  Future<String?> _refreshAccessTokenSingleFlight() async {
    if (_refreshCompleter != null) {
      return _refreshCompleter!.future;
    }

    final completer = Completer<String?>();
    _refreshCompleter = completer;

    try {
      final storedRefresh = await tokenStorage.readRefreshToken();
      if (storedRefresh == null || storedRefresh.isEmpty) {
        completer.complete(null);
        return null;
      }

      final response = await refreshDio.post<Map<String, dynamic>>(
        '/v1/auth/refresh',
        data: {'refreshToken': storedRefresh},
        options: Options(
          headers: const {
            'Content-Type': 'application/json',
            'Accept': 'application/json',
            'X-Client-Type': 'mobile',
          },
        ),
      );

      final data = response.data;
      final newAccess = data?['accessToken'] as String?;
      final newRefresh = data?['refreshToken'] as String?;

      if (newAccess == null || newAccess.isEmpty || newRefresh == null || newRefresh.isEmpty) {
        completer.complete(null);
        return null;
      }

      accessTokenStore.setToken(newAccess);
      await tokenStorage.saveRefreshToken(newRefresh);
      completer.complete(newAccess);
      return newAccess;
    } catch (_) {
      completer.complete(null);
      return null;
    } finally {
      _refreshCompleter = null;
    }
  }
}

/// Factory creating configured Dio instances for CyberLab AI API calls.
class DioClientFactory {
  const DioClientFactory._();

  static Dio create({
    required AccessTokenStore accessTokenStore,
    required TokenStorage tokenStorage,
    String? baseUrl,
    void Function()? onSessionExpired,
  }) {
    final resolvedBaseUrl = baseUrl ?? AppConfig.apiBaseUrl;

    final baseOptions = BaseOptions(
      baseUrl: resolvedBaseUrl,
      connectTimeout: const Duration(seconds: 15),
      receiveTimeout: const Duration(seconds: 15),
      sendTimeout: const Duration(seconds: 15),
      headers: const {
        'Content-Type': 'application/json',
        'Accept': 'application/json',
        'X-Client-Type': 'mobile',
      },
    );

    final dio = Dio(baseOptions);
    final refreshDio = Dio(baseOptions);

    dio.interceptors.add(
      AuthInterceptor(
        dio: dio,
        refreshDio: refreshDio,
        accessTokenStore: accessTokenStore,
        tokenStorage: tokenStorage,
        onSessionExpired: onSessionExpired,
      ),
    );

    return dio;
  }
}
