import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'package:cyberlab_ai_mobile/app/app.dart';
import 'package:cyberlab_ai_mobile/core/storage/secure_token_storage.dart';
import 'package:cyberlab_ai_mobile/features/auth/presentation/providers/auth_provider.dart';

class _EmptyTokenStorage implements TokenStorage {
  @override
  Future<void> clearRefreshToken() async {}

  @override
  Future<String?> readRefreshToken() async => null;

  @override
  Future<void> saveRefreshToken(String refreshToken) async {}
}

void main() {
  testWidgets('CyberLabApp routes unauthenticated user from Splash to Login and supports Tamil switch',
      (tester) async {
    SharedPreferences.setMockInitialValues({});

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          tokenStorageProvider.overrideWithValue(_EmptyTokenStorage()),
        ],
        child: const CyberLabApp(),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('CyberLab AI'), findsWidgets);
    expect(find.text('Learn. Practice. Secure. Evolve.'), findsOneWidget);
    expect(find.text('Sign In'), findsOneWidget);

    // Switch to Tamil and verify UI updates
    await tester.tap(find.text('தமிழ்'));
    await tester.pumpAndSettle();

    expect(find.text('உள்நுழை'), findsOneWidget);
    expect(find.text('EN'), findsOneWidget);
  });
}
