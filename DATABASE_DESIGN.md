# CyberLab AI — Database Design

This document describes the relational schema, ASP.NET Core Identity integration, security controls, auditing strategy, and EF Core 10 conventions for the **CyberLabAI** SQL Server database.

## 1. Database Overview

- **Engine:** Microsoft SQL Server 2022
- **Database Name:** `CyberLabAI`
- **ORM:** Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.SqlServer` `10.0.16`)
- **DbContext:** [`CyberLabDbContext`](backend/src/CyberLabAI.Infrastructure/Persistence/CyberLabDbContext.cs) (`IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`)
- **Primary Key Strategy:** `uniqueidentifier` (`Guid`) across all Identity and domain entities.
- **Timestamp Strategy:** All timestamps are stored as `datetime2(3)` in UTC and enforced globally via `UtcDateTimeConverter` and `NullableUtcDateTimeConverter`.

---

## 2. Entity Relationship Diagram

```mermaid
erDiagram
    AspNetUsers ||--o| UserProfiles : "1:1 (Cascade)"
    AspNetUsers ||--o| UserPreferences : "1:1 (Cascade)"
    AspNetUsers ||--o{ RefreshTokens : "1:N (Cascade)"
    AspNetUsers ||--o{ AspNetUserRoles : "1:N (Cascade)"
    AspNetRoles ||--o{ AspNetUserRoles : "1:N (Cascade)"
    AspNetUsers ||--o{ AspNetUserClaims : "1:N (Cascade)"
    AspNetUsers ||--o{ AspNetUserLogins : "1:N (Cascade)"
    AspNetUsers ||--o{ AspNetUserTokens : "1:N (Cascade)"
    AspNetRoles ||--o{ AspNetRoleClaims : "1:N (Cascade)"

    AspNetUsers {
        uniqueidentifier Id PK
        nvarchar UserName
        nvarchar NormalizedUserName UK
        nvarchar Email
        nvarchar NormalizedEmail UK
        nvarchar PasswordHash
        bit IsActive
        datetime2 LastLoginAtUtc
        datetime2 CreatedAtUtc
        nvarchar CreatedBy
        datetime2 UpdatedAtUtc
        nvarchar UpdatedBy
    }

    AspNetRoles {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar NormalizedName UK
        nvarchar Description
        bit IsSystemRole
        datetime2 CreatedAtUtc
        nvarchar CreatedBy
        datetime2 UpdatedAtUtc
        nvarchar UpdatedBy
    }

    UserProfiles {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK,UK
        nvarchar FirstName
        nvarchar LastName
        nvarchar DisplayName
        nvarchar Bio
        nvarchar AvatarUrl
        nvarchar Organization
        nvarchar JobTitle
        nvarchar CountryCode
        datetime2 CreatedAtUtc
        nvarchar CreatedBy
        datetime2 UpdatedAtUtc
        nvarchar UpdatedBy
    }

    UserPreferences {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK,UK
        nvarchar Theme
        nvarchar Language
        nvarchar TimeZoneId
        bit EmailNotificationsEnabled
        bit PushNotificationsEnabled
        bit SecurityAlertsEnabled
        datetime2 CreatedAtUtc
        nvarchar CreatedBy
        datetime2 UpdatedAtUtc
        nvarchar UpdatedBy
    }

    RefreshTokens {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar TokenHash UK
        uniqueidentifier TokenFamilyId
        datetime2 ExpiresAtUtc
        datetime2 RevokedAtUtc
        nvarchar ReplacedByTokenHash
        nvarchar RevocationReason
        nvarchar CreatedByIp
        nvarchar RevokedByIp
        nvarchar UserAgent
        datetime2 CreatedAtUtc
        nvarchar CreatedBy
        datetime2 UpdatedAtUtc
        nvarchar UpdatedBy
    }
```

---

## 3. Clean Architecture Separation

| Layer | Responsibility | Key Types |
| --- | --- | --- |
| **Domain** (`CyberLabAI.Domain`) | Pure domain entities, auditing contract, role constants (zero EF Core/Identity dependencies) | `BaseEntity`, `IAuditableEntity`, `UserProfile`, `UserPreference`, `RefreshToken`, `SystemRoles` |
| **Application** (`CyberLabAI.Application`) | Persistence and runtime abstractions | `ICyberLabDbContext`, `IDateTimeProvider`, `ICurrentUserService`, `IDatabaseInitializer` |
| **Infrastructure** (`CyberLabAI.Infrastructure`) | ASP.NET Core Identity entities, EF Core 10 context, Fluent API configurations, UTC converters, auditing interceptor, migrations, role seeding | `ApplicationUser`, `ApplicationRole`, `CyberLabDbContext`, `AuditableEntitySaveChangesInterceptor`, `CyberLabDbContextInitializer` |
| **API** (`CyberLabAI.API`) | Composition root, `CurrentUserService`, `--init-db` initialization entry point | `Program.cs`, `CurrentUserService` |

---

## 4. Tables, Keys, Indexes, and Constraints

### 4.1 Identity Tables (ASP.NET Core Identity with `Guid` keys)
- **`AspNetUsers`** (`ApplicationUser`)
  - PK: `Id` (`uniqueidentifier`)
  - Indexes: `UserNameIndex` (unique on `NormalizedUserName`), `EmailIndex` (`NormalizedEmail`), `IX_AspNetUsers_IsActive`, `IX_AspNetUsers_CreatedAtUtc`
  - Custom columns: `IsActive` (default `1`), `LastLoginAtUtc`, plus audit columns (`CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`)
- **`AspNetRoles`** (`ApplicationRole`)
  - PK: `Id` (`uniqueidentifier`)
  - Indexes: `RoleNameIndex` (unique on `NormalizedName`)
  - Custom columns: `Description` (`nvarchar(256)`), `IsSystemRole` (default `0`), plus audit columns
- **`AspNetUserRoles`**, **`AspNetUserClaims`**, **`AspNetUserLogins`**, **`AspNetUserTokens`**, **`AspNetRoleClaims`**
  - Standard ASP.NET Core Identity join and claim tables with cascading FKs to `AspNetUsers` and `AspNetRoles`.

### 4.2 Domain Tables
- **`UserProfiles`** (`UserProfile`)
  - PK: `Id` (`uniqueidentifier`)
  - FK: `UserId` → `AspNetUsers(Id)` (`ON DELETE CASCADE`)
  - Constraints & Indexes:
    - `UX_UserProfiles_UserId` (**UNIQUE** on `UserId`, enforcing strict 1:1)
    - `IX_UserProfiles_DisplayName` (non-clustered index on `DisplayName`)
- **`UserPreferences`** (`UserPreference`)
  - PK: `Id` (`uniqueidentifier`)
  - FK: `UserId` → `AspNetUsers(Id)` (`ON DELETE CASCADE`)
  - Defaults: `Theme = 'system'`, `Language = 'en-US'`, `TimeZoneId = 'UTC'`, notifications enabled (`1`)
  - Constraints & Indexes:
    - `UX_UserPreferences_UserId` (**UNIQUE** on `UserId`, enforcing strict 1:1)
- **`RefreshTokens`** (`RefreshToken`)
  - PK: `Id` (`uniqueidentifier`)
  - FK: `UserId` → `AspNetUsers(Id)` (`ON DELETE CASCADE`)
  - Constraints & Indexes:
    - `UX_RefreshTokens_TokenHash` (**UNIQUE** on `TokenHash`)
    - `IX_RefreshTokens_TokenFamilyId` (supports rotation chain revocation on token reuse detection)
    - `IX_RefreshTokens_UserId_RevokedAtUtc_ExpiresAtUtc` (composite index for active session lookup)
    - `IX_RefreshTokens_ExpiresAtUtc` (supports scheduled cleanup of expired tokens)

---

## 5. Security, Auditing, and UTC Conventions

- **No Plain-Text Passwords or Tokens:**
  - User passwords are hashed with ASP.NET Core Identity's PBKDF2 `PasswordHasher<ApplicationUser>` (minimum length 12, upper/lower/digit/symbol, 4 unique chars, 5-attempt lockout for 15 minutes).
  - Refresh tokens are persisted solely as cryptographic hashes (`TokenHash`, `ReplacedByTokenHash`). Raw tokens are never written to the database.
  - Connection strings are never committed to `appsettings.json`; they are injected via environment variables (`ConnectionStrings__DefaultConnection`) or `dotnet user-secrets`.
- **Automatic Entity Auditing:**
  - `AuditableEntitySaveChangesInterceptor` stamps `CreatedAtUtc` and `CreatedBy` on insert and `UpdatedAtUtc` and `UpdatedBy` on update while marking `CreatedAtUtc`/`CreatedBy` immutable on updates.
- **UTC Enforcement:**
  - `CyberLabDbContext.ConfigureConventions` registers `UtcDateTimeConverter` and `NullableUtcDateTimeConverter` for every `DateTime` / `DateTime?` property so all values are normalized to UTC on write and materialized with `DateTimeKind.Utc` on read.

---

## 6. Seeded Default Roles

`CyberLabDbContextInitializer.SeedAsync` idempotently creates the following 6 system roles via `RoleManager<ApplicationRole>` (with `IsSystemRole = true`):

| Role | Description |
| --- | --- |
| `SuperAdmin` | Unrestricted platform super administrator. |
| `Admin` | Platform administrator managing users, roles, and system settings. |
| `Instructor` | Course and lab instructor managing educational content and learners. |
| `Student` | Enrolled learner accessing coursework and guided labs. |
| `Professional` | Industry practitioner accessing professional training tracks. |
| `PublicUser` | Standard registered user with public-tier platform access. |
