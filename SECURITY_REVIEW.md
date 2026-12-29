# CyberLab AI — Phase 1 Security Review

**Review Date:** 2026-12-29  
**Scope:** ASP.NET Core 10 API, SQL Server 2022 (`CyberLabAI`), React Web Client, Flutter Android Client

---

## 1. Security Verification Matrix

| Security Control | Status | Implementation & Verification Evidence |
| --- | --- | --- |
| **Unauthorized API access** | **VERIFIED** | `GET /api/v1/users/profile`, `PUT /api/v1/users/profile`, `GET /api/v1/dashboard`, and `GET /api/v1/admin/status` return `401 Unauthorized` without a valid Bearer JWT. |
| **Invalid JWT** | **VERIFIED** | `SecurityAndValidationTests.InvalidAndExpiredJwtAreRejectedWith401` confirms malformed or improperly signed JWTs return `401 Unauthorized`. |
| **Expired JWT** | **VERIFIED** | `SecurityAndValidationTests.InvalidAndExpiredJwtAreRejectedWith401` confirms expired JWTs (beyond 30s clock skew) return `401 Unauthorized`. |
| **Account status enforcement** | **VERIFIED** | `JwtBearerEvents.OnTokenValidated` queries `UserManager<ApplicationUser>` on authenticated requests; deactivated (`IsActive = false`) or locked accounts are immediately rejected (`401` on JWT, `403` on login). |
| **Password hashing & policy** | **VERIFIED** | ASP.NET Core Identity PBKDF2 salted hashing (`PasswordHash`). Enforces minimum 12 characters, uppercase, lowercase, digit, symbol, 4 unique characters, and 5-attempt lockout (15 min). |
| **Refresh token rotation** | **VERIFIED** | 64-byte CSPRNG refresh tokens are stored exclusively as SHA-256 hex hashes (`RefreshTokens.TokenHash`, unique index `UX_RefreshTokens_TokenHash`). Every refresh revokes the prior token (`ReplacedByTokenHash`) and issues a new token in the same `TokenFamilyId`. |
| **Refresh token reuse detection** | **VERIFIED** | `AuthIntegrationTests.WebCookieRefreshEnforcesCsrfRotatesTokensDetectsReuseAndSupportsLogout` confirms replaying a rotated token revokes the entire `TokenFamilyId` and blocks all tokens in that family (`401`). |
| **Browser cookie hardening** | **VERIFIED** | Web refresh tokens are stored in `__Host-CyberLab.RefreshToken` with `HttpOnly; Secure; SameSite=Strict; Path=/`. Refresh tokens are omitted (`null`) from web JSON responses and never written to `localStorage`. |
| **CSRF protection (Web)** | **VERIFIED** | Double-submit cookie pattern (`XSRF-TOKEN` cookie + `X-CSRF-TOKEN` header verified with `CryptographicOperations.FixedTimeEquals`) enforced on cookie-based `POST /api/v1/auth/refresh` and `POST /api/v1/auth/logout`. Missing/mismatched CSRF tokens return `403 Forbidden`. |
| **Mobile secure storage** | **VERIFIED** | Flutter client stores refresh tokens exclusively in `flutter_secure_storage` (Android Keystore / iOS Keychain) and keeps short-lived JWTs strictly in memory (`AccessTokenStore`). |
| **Invalid input & validation** | **VERIFIED** | Data-annotation validation on all auth and profile DTOs returns `400 Bad Request` without leaking stack traces or SQL exceptions. |
| **Rate limiting** | **VERIFIED** | ASP.NET Core fixed-window per-IP rate limiting (`auth-strict` and `auth-refresh`) tested in `AuthIntegrationTests.AuthEndpointsEnforceRateLimiting` (`429 Too Many Requests`). |
| **CORS policy** | **VERIFIED** | Explicit allow-list with `AllowCredentials()` and restricted headers (`Authorization`, `Content-Type`, `X-CSRF-TOKEN`, `X-Client-Type`). `SecurityAndValidationTests.CorsAllowsConfiguredOriginAndBlocksUntrustedOrigin` verified untrusted origins are denied. |
| **Sensitive data exposure** | **VERIFIED** | Automated checks confirm API responses never expose `passwordHash`, `securityStamp`, `concurrencyStamp`, or `tokenHash`; forgot-password and resend-verification endpoints return uniform non-enumerating messages; no secrets exist in committed `appsettings.json` or `.env.example` files. |
| **Role-based authorization** | **VERIFIED** | Administrative endpoints (`/api/v1/admin/*`) enforce `AuthorizationPolicies.RequireAdmin` (`SuperAdmin`, `Admin`); `PublicUser` receives `403 Forbidden`. |
| **Dependency security** | **VERIFIED** | Resolved NuGet advisory `NU1903` by pinning `Microsoft.Bcl.Cryptography` `10.0.16`; `npm install` reported `0 vulnerabilities`. |

---

## 2. Production Hardening Checklist (Before External Deployment)

- Terminate TLS 1.2/1.3 at the ingress/reverse proxy and enable `app.UseHsts()` and `app.UseHttpsRedirection()` in Production.
- Supply `ConnectionStrings__DefaultConnection` and `Jwt__SigningKey` (>= 256-bit cryptographically random key) via a managed secrets store (e.g., Azure Key Vault, AWS Secrets Manager, or GCP Secret Manager).
- Replace `LoggingEmailNotificationService` with a production transactional email provider (SPF/DKIM/DMARC configured) for email verification and password reset delivery.
- Restrict `Cors:AllowedOrigins` to exact HTTPS production web origins only.
- Configure forwarded headers (`UseForwardedHeaders`) when deploying behind a load balancer so per-IP rate limiting partitions by client IP accurately.
