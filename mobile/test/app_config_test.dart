import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:cyberlab_ai_mobile/core/config/app_config.dart';

void main() {
  group('AppConfig.resolveApiBaseUrl', () {
    test('uses 10.0.2.2 on Android Emulator in development by default', () {
      final url = AppConfig.resolveApiBaseUrl(
        configuredUrl: '',
        env: AppEnvironment.development,
        platformOverride: TargetPlatform.android,
        isWebOverride: false,
      );

      expect(url, equals('http://10.0.2.2:5000/api'));
      expect(url.contains('localhost'), isFalse);
    });

    test('rewrites localhost to 10.0.2.2 on Android Emulator', () {
      final url = AppConfig.resolveApiBaseUrl(
        configuredUrl: 'http://localhost:5000/api/',
        env: AppEnvironment.development,
        platformOverride: TargetPlatform.android,
        isWebOverride: false,
      );

      expect(url, equals('http://10.0.2.2:5000/api'));
    });

    test('throws StateError in production if API_BASE_URL is not configured', () {
      expect(
        () => AppConfig.resolveApiBaseUrl(
          configuredUrl: '',
          env: AppEnvironment.production,
          platformOverride: TargetPlatform.android,
          isWebOverride: false,
        ),
        throwsStateError,
      );
    });

    test('uses explicit HTTPS URL in production without trailing slash', () {
      final url = AppConfig.resolveApiBaseUrl(
        configuredUrl: 'https://api.cyberlab.example/api/',
        env: AppEnvironment.production,
        platformOverride: TargetPlatform.android,
        isWebOverride: false,
      );

      expect(url, equals('https://api.cyberlab.example/api'));
    });
  });
}
