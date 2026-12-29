import 'package:flutter_test/flutter_test.dart';

import 'package:cyberlab_ai_mobile/core/storage/secure_token_storage.dart';

class _InMemoryTokenStorage implements TokenStorage {
  String? _token;

  @override
  Future<void> saveRefreshToken(String refreshToken) async {
    _token = refreshToken;
  }

  @override
  Future<String?> readRefreshToken() async => _token;

  @override
  Future<void> clearRefreshToken() async {
    _token = null;
  }
}

void main() {
  test('TokenStorage saves, reads, rotates, and clears refresh tokens', () async {
    final storage = _InMemoryTokenStorage();

    expect(await storage.readRefreshToken(), isNull);

    await storage.saveRefreshToken('token-v1');
    expect(await storage.readRefreshToken(), equals('token-v1'));

    await storage.saveRefreshToken('token-v2');
    expect(await storage.readRefreshToken(), equals('token-v2'));

    await storage.clearRefreshToken();
    expect(await storage.readRefreshToken(), isNull);
  });
}
