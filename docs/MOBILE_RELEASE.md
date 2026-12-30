# CyberLab AI — Android Mobile Release Guide

## 1. Local Android Emulator Run

The Flutter app automatically resolves `10.0.2.2` on Android Emulator in development (never `localhost`):

```bash
cd mobile
flutter pub get
flutter run --dart-define=ENV=development --dart-define=API_BASE_URL=http://10.0.2.2:5000/api
```

## 2. Generate Release Signing Keystore (One-Time)

Keep your keystore and `key.properties` **outside Git** (never commit secrets):

```bash
keytool -genkey -v -keystore ~/cyberlab-upload-keystore.jks \
  -keyalg RSA -keysize 2048 -validity 10000 -alias cyberlab-upload
```

Create `mobile/android/key.properties` (gitignored):

```properties
storePassword=<keystore-password>
keyPassword=<key-password>
keyAlias=cyberlab-upload
storeFile=/path/to/cyberlab-upload-keystore.jks
```

## 3. Build Release APK & Play Store App Bundle (AAB)

Production builds **require** an explicit HTTPS `API_BASE_URL`:

```bash
cd mobile

# Play Store Android App Bundle (.aab)
flutter build appbundle --release \
  --dart-define=ENV=production \
  --dart-define=API_BASE_URL=https://api.cyberlab.yourdomain.com/api

# Direct sideload APK (.apk)
flutter build apk --release \
  --dart-define=ENV=production \
  --dart-define=API_BASE_URL=https://api.cyberlab.yourdomain.com/api
```

## 4. Pre-Release Security & Quality Checklist
- [x] Refresh tokens stored exclusively in `FlutterSecureStorage` (Android Keystore-backed).
- [x] Offline read cache (`OfflineCacheService`) stores only non-sensitive Dashboard snapshots, never tokens.
- [x] Production builds enforce explicit `API_BASE_URL` (fail-fast `StateError` if missing).
- [x] `flutter analyze` passes with 0 warnings/errors.
- [x] `flutter test` passes all unit, widget, and live-backend integration tests.
