# CyberLab AI — Phase 1 Test Report

**Date:** 2026-12-29  
**Environment:** Ubuntu 24.04 • .NET SDK `10.0.115` • SQL Server 2022 (`Docker`) • Node.js `v22.23.5` • Flutter `3.50.0` / Dart `3.14.0`

---

## 1. Executed Quality Gates

| Suite | Command Executed | Result | Details |
| --- | --- | --- | --- |
| **Backend Build** | `dotnet build CyberLabAI.slnx --no-incremental` | **PASS** | 7/7 projects compiled, 0 errors |
| **Backend Unit & SQL Server Integration Tests** | `dotnet test CyberLabAI.slnx --no-build --verbosity normal` | **PASS** | **16/16 passed** (`CyberLabAI.API.Tests`: 12, `CyberLabAI.Domain.Tests`: 3, `CyberLabAI.Application.Tests`: 1) |
| **Web Lint** | `npm run lint` (`oxlint`) | **PASS** | 0 errors (4 non-blocking Fast Refresh / effect warnings) |
| **Web Production Build** | `npm run build` (`tsc -b && vite build`) | **PASS** | Built cleanly in `822ms` (`index-*.css` 27.85 kB, `index-*.js` 416.16 kB) |
| **Web Unit Tests (`npm test`)** | N/A | **N/A** | No `test` script configured in `frontend/package.json`; verified via `tsc -b`, `oxlint`, live browser QA, and Vite-proxied API integration checks |
| **Mobile Static Analysis** | `flutter analyze` | **PASS** | **No issues found** |
| **Mobile Unit, Widget & Live Backend Tests** | `flutter test --dart-define=LIVE_API_BASE_URL=http://127.0.0.1:5000/api -r expanded` | **PASS** | **10/10 passed** |

---

## 2. Backend & SQL Server Verification Matrix

All backend integration tests executed via `WebApplicationFactory<Program>` against live **SQL Server 2022** (`CyberLabAI_Tests` and `CyberLabAI`) using real ASP.NET Core Identity and real HMAC-SHA256 JWTs (zero mock authentication).

| Requirement | Status | Verification Evidence |
| --- | --- | --- |
| Database connectivity | **PASS** | Live SQL Server 2022 container (`cyberlab-ai-sqlserver`) verified via `sqlcmd` and EF Core `MigrateAsync` |
| EF Core migrations | **PASS** | `20261229180125_InitialCreate` applied cleanly; all 11 tables and 6 system roles verified in `CyberLabAI` |
| Registration | **PASS** | `AuthIntegrationTests.RegistrationLoginProfileAndAdminAuthorizationWorkEndToEnd` (`201 Created`, `PublicUser` role, `UserProfile` + `UserPreference` created) |
| Login | **PASS** | Valid credentials → `200 OK`; invalid password → `401 Unauthorized`; inactive user → `403 Forbidden` |
| Refresh token rotation | **PASS** | `AuthIntegrationTests.WebCookieRefreshEnforcesCsrfRotatesTokensDetectsReuseAndSupportsLogout` & `MobileClientUsesJsonRefreshTokensAndSupportsForgotPasswordFoundation` |
| Logout | **PASS** | Revokes refresh token in SQL Server, clears web cookies, and rejects subsequent refresh with `401 Unauthorized` |
| Profile retrieval | **PASS** | `GET /api/v1/users/profile` returns `401` unauthenticated and `200 OK` with user/profile/roles when authenticated |
| Profile update | **PASS** | `PUT /api/v1/users/profile` validates input and persists changes to `UserProfiles` with UTC audit timestamps |
| Role authorization | **PASS** | `GET /api/v1/admin/status` returns `403 Forbidden` for `PublicUser` and `200 OK` after `Admin` role assignment |
| API validation | **PASS** | `SecurityAndValidationTests.InvalidInputReturns400ValidationErrorWithoutExposingInternals` & invalid `CountryCode` → `400 Bad Request` |
| Error handling | **PASS** | Standardized RFC 7807 `ProblemDetails` responses without stack traces or SQL internals |
| Dashboard API | **PASS** | `SecurityAndValidationTests.ApiResponsesNeverExposeSensitiveSecurityFieldsAndDashboardReturnsLiveSummary` (`GET /api/v1/dashboard`) |

---

## 3. React Web Verification Matrix

| Requirement | Status | Verification Evidence |
| --- | --- | --- |
| Registration | **PASS** | Live `POST /api/v1/auth/register` through Vite proxy returned `201 Created` with `__Host-CyberLab.RefreshToken` + `XSRF-TOKEN` cookies |
| Login | **PASS** | Browser sign-in on `/login` redirected cleanly to `/dashboard` |
| Dashboard | **PASS** | All 8 widgets (Welcome, Learning Progress, Enrolled Courses, Completed Lessons, Practice Labs, Quiz Performance, Recent Activities, Recommended Learning) rendered live data from `GET /api/v1/dashboard` |
| Protected routes | **PASS** | Unauthenticated navigation to `/dashboard` redirected to `/login`; `/admin` guarded by `SuperAdmin`/`Admin` roles |
| Session expiration | **PASS** | Axios 401 interceptor triggers single-flight refresh and invokes `AuthProvider` expired-session handler + banner on failure |
| Refresh token flow | **PASS** | Browser `page.reload()` on `/dashboard` executed a single clean `POST /api/v1/auth/refresh` rotation (`200 OK`) with `X-CSRF-TOKEN` |
| Profile update | **PASS** | Verified `GET` & `PUT /api/v1/users/profile` through live Vite proxy (`200 OK`, persisted `Organization`, `JobTitle`, `CountryCode`) |
| Language switching | **PASS** | Live browser toggle between English (`EN`) and Tamil (`தமிழ்`) updated headings, navigation, and controls cleanly |
| Dark & Light Theme | **PASS** | Live browser toggle verified `dark` class addition/removal on `<html>` with `#0B1120` / `#151F32` / `#8B5CF6` / `#22C55E` palette |
| Responsive design | **PASS** | Browser verified zero horizontal overflow at Desktop (`1440×900`), Tablet (`768×1024`), and Mobile (`375×812`), including mobile slide-over drawer |

---

## 4. Flutter Android Verification Matrix

| Requirement | Status | Verification Evidence |
| --- | --- | --- |
| Registration | **PASS** | `live_backend_integration_test.dart` against live `http://127.0.0.1:5000/api` |
| Login | **PASS** | `live_backend_integration_test.dart` verified JWT, refresh token, and `PublicUser` role |
| Dashboard | **PASS** | `live_backend_integration_test.dart` fetched live `GET /api/v1/dashboard` summary and SQL Server activities |
| Token storage | **PASS** | `secure_token_storage_test.dart` + `SecureTokenStorage` backed by `flutter_secure_storage` (`11.2.0`) |
| Session renewal | **PASS** | `live_backend_integration_test.dart` replaced access token with an invalid JWT and verified `AuthInterceptor` automatically rotated the refresh token and retried `GET /api/v1/dashboard` (`200 OK`) |
| Profile update | **PASS** | `live_backend_integration_test.dart` verified `GET` & `PUT /api/v1/users/profile` persistence |
| Logout | **PASS** | `live_backend_integration_test.dart` verified server revocation, local token wipe, and `restoreSession() == null` |
| Network error handling | **PASS** | `network_error_handling_test.dart` verified offline mapping for `connectionError`, `connectionTimeout`, `SocketException`, and HTTP `ProblemDetails` |
| Emulator host config | **PASS** | `app_config_test.dart` verified `10.0.2.2` default & `localhost` rewrite on Android, plus `StateError` if production `API_BASE_URL` is omitted |
| Splash, Routing & Tamil | **PASS** | `widget_test.dart` verified Splash → Login routing, branding, and live Tamil (`தமிழ்`) switching |

---

## 5. Defects Found & Resolved During Testing

1. **Tailwind v4 dev-mode compilation on Vite 8**: Switched from `@tailwindcss/vite` to `@tailwindcss/postcss` (`frontend/postcss.config.js`).
2. **Backend dev port mismatch (`5055` vs `5000`)**: Aligned `launchSettings.json` to `http://localhost:5000` and added `http://127.0.0.1:5173` to `appsettings.Development.json` CORS origins.
3. **React 19 `StrictMode` double-refresh race**: Deduplicated `performCookieRefresh()` via a single-flight promise in `frontend/src/lib/apiClient.ts` so double-invoked effects share a single rotation request.
4. **Transitive NuGet vulnerability (`NU1903`)**: Pinned `Microsoft.Bcl.Cryptography` to `10.0.16` in `CyberLabAI.Infrastructure.csproj`.
5. **Flutter 3.50 `material.dart` deprecation**: Migrated imports to `package:material_ui/material_ui.dart`.
