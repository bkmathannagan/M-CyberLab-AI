import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Abstraction for persisting sensitive mobile refresh tokens in platform secure storage.
abstract class TokenStorage {
  Future<void> saveRefreshToken(String refreshToken);
  Future<String?> readRefreshToken();
  Future<void> clearRefreshToken();
}

/// Stores mobile refresh tokens in Keychain (iOS/macOS) and Keystore-backed storage (Android).
class SecureTokenStorage implements TokenStorage {
  SecureTokenStorage({FlutterSecureStorage? storage})
      : _storage = storage ??
            const FlutterSecureStorage(
              iOptions: IOSOptions(
                accessibility: KeychainAccessibility.first_unlock,
              ),
            );

  static const String _refreshTokenKey = 'cyberlab_ai_refresh_token';

  final FlutterSecureStorage _storage;

  @override
  Future<void> saveRefreshToken(String refreshToken) {
    return _storage.write(key: _refreshTokenKey, value: refreshToken);
  }

  @override
  Future<String?> readRefreshToken() {
    return _storage.read(key: _refreshTokenKey);
  }

  @override
  Future<void> clearRefreshToken() {
    return _storage.delete(key: _refreshTokenKey);
  }
}
