import '../entities/auth_user.dart';

abstract class AuthRepository {
  Future<AuthSession> register({
    required String email,
    required String password,
    required String confirmPassword,
    required String firstName,
    required String lastName,
    String? displayName,
  });

  Future<AuthSession> login({
    required String email,
    required String password,
  });

  Future<AuthSession?> restoreSession();

  Future<void> logout({bool revokeAllSessions = false});

  Future<String> forgotPassword({required String email});

  Future<String> resetPassword({
    required String email,
    required String token,
    required String newPassword,
  });
}
