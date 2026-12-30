import 'package:dio/dio.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/network/dio_client.dart';
import '../../../../core/storage/secure_token_storage.dart';
import '../../domain/entities/auth_user.dart';
import '../../domain/repositories/auth_repository.dart';

class AuthRepositoryImpl implements AuthRepository {
  AuthRepositoryImpl({
    required this.dio,
    required this.accessTokenStore,
    required this.tokenStorage,
  });

  final Dio dio;
  final AccessTokenStore accessTokenStore;
  final TokenStorage tokenStorage;

  @override
  Future<AuthSession> register({
    required String email,
    required String password,
    required String confirmPassword,
    required String firstName,
    required String lastName,
    String? displayName,
  }) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/auth/register',
        data: {
          'email': email.trim(),
          'password': password,
          'confirmPassword': confirmPassword,
          'firstName': firstName.trim(),
          'lastName': lastName.trim(),
          if (displayName != null && displayName.trim().isNotEmpty)
            'displayName': displayName.trim(),
        },
      );

      final session = AuthSession.fromJson(response.data!);
      await _persistTokens(session);
      return session;
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<AuthSession> login({
    required String email,
    required String password,
  }) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/auth/login',
        data: {
          'email': email.trim(),
          'password': password,
        },
      );

      final session = AuthSession.fromJson(response.data!);
      await _persistTokens(session);
      return session;
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<AuthSession?> restoreSession() async {
    final storedRefresh = await tokenStorage.readRefreshToken();
    if (storedRefresh == null || storedRefresh.isEmpty) {
      return null;
    }

    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/auth/refresh',
        data: {'refreshToken': storedRefresh},
      );

      final session = AuthSession.fromJson(response.data!);
      await _persistTokens(session);
      return session;
    } on DioException catch (e) {
      final statusCode = e.response?.statusCode;
      if (statusCode == 401 || statusCode == 403) {
        accessTokenStore.clear();
        await tokenStorage.clearRefreshToken();
        return null;
      }
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<void> logout({bool revokeAllSessions = false}) async {
    final storedRefresh = await tokenStorage.readRefreshToken();
    try {
      await dio.post<Map<String, dynamic>>(
        '/v1/auth/logout',
        data: {
          'refreshToken': storedRefresh,
          'revokeAllSessions': revokeAllSessions,
        },
      );
    } on DioException {
      // Always clear local credentials even if server token already expired
    } finally {
      accessTokenStore.clear();
      await tokenStorage.clearRefreshToken();
    }
  }

  @override
  Future<String> forgotPassword({required String email}) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/auth/forgot-password',
        data: {'email': email.trim()},
      );
      return response.data?['message'] as String? ??
          'If an account exists for that email, password reset instructions have been sent.';
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  @override
  Future<String> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  }) async {
    try {
      final response = await dio.post<Map<String, dynamic>>(
        '/v1/auth/reset-password',
        data: {
          'email': email.trim(),
          'token': token.trim(),
          'newPassword': newPassword,
        },
      );
      return response.data?['message'] as String? ?? 'Password updated successfully.';
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> _persistTokens(AuthSession session) async {
    accessTokenStore.setToken(session.accessToken);
    if (session.refreshToken.isNotEmpty) {
      await tokenStorage.saveRefreshToken(session.refreshToken);
    }
  }
}
