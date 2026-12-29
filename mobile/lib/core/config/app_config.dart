import 'package:flutter/foundation.dart';

enum AppEnvironment {
  development,
  testing,
  production,
}

/// Centralized, non-hardcoded runtime configuration supplied via `--dart-define`
/// or `--dart-define-from-file=.env`.
class AppConfig {
  const AppConfig._();

  static const String appName = String.fromEnvironment(
    'APP_NAME',
    defaultValue: 'CyberLab AI',
  );

  static const String tagline = 'Learn. Practice. Secure. Evolve.';

  static const String _rawEnvironment = String.fromEnvironment(
    'ENVIRONMENT',
    defaultValue: 'development',
  );

  static const String _rawApiBaseUrl = String.fromEnvironment(
    'API_BASE_URL',
    defaultValue: '',
  );

  static AppEnvironment get environment => parseEnvironment(_rawEnvironment);

  static AppEnvironment parseEnvironment(String value) {
    switch (value.trim().toLowerCase()) {
      case 'production':
      case 'prod':
        return AppEnvironment.production;
      case 'testing':
      case 'test':
      case 'staging':
        return AppEnvironment.testing;
      default:
        return AppEnvironment.development;
    }
  }

  /// Resolves the API base URL for the active environment and platform.
  ///
  /// - Never hardcodes a production URL: production builds MUST supply `API_BASE_URL`.
  /// - On Android Emulator in development, defaults to `http://10.0.2.2:5000/api`
  ///   and rewrites accidental `localhost` / `127.0.0.1` hostnames to `10.0.2.2`.
  static String resolveApiBaseUrl({
    String? configuredUrl,
    AppEnvironment? env,
    TargetPlatform? platformOverride,
    bool? isWebOverride,
  }) {
    final activeEnv = env ?? environment;
    final raw = (configuredUrl ?? _rawApiBaseUrl).trim();
    final isWeb = isWebOverride ?? kIsWeb;
    final platform = platformOverride ?? defaultTargetPlatform;

    if (activeEnv == AppEnvironment.production) {
      if (raw.isEmpty) {
        throw StateError(
          'API_BASE_URL must be explicitly provided via --dart-define for production builds.',
        );
      }
      return _stripTrailingSlash(raw);
    }

    if (raw.isEmpty) {
      if (!isWeb && platform == TargetPlatform.android) {
        // Android Emulator routes host loopback through 10.0.2.2 (never localhost).
        return 'http://10.0.2.2:5000/api';
      }
      return 'http://127.0.0.1:5000/api';
    }

    final normalized = _stripTrailingSlash(raw);
    if (!isWeb && platform == TargetPlatform.android) {
      return rewriteLocalhostForAndroidEmulator(normalized);
    }

    return normalized;
  }

  static String get apiBaseUrl => resolveApiBaseUrl();

  /// Replaces `localhost` or `127.0.0.1` with `10.0.2.2` when running inside the Android Emulator.
  static String rewriteLocalhostForAndroidEmulator(String url) {
    final uri = Uri.tryParse(url);
    if (uri == null) return url;

    if (uri.host == 'localhost' || uri.host == '127.0.0.1') {
      return uri.replace(host: '10.0.2.2').toString();
    }
    return url;
  }

  static String _stripTrailingSlash(String url) =>
      url.endsWith('/') ? url.substring(0, url.length - 1) : url;
}
