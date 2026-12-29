# CyberLab AI — Architecture

This document defines the architectural boundaries, project dependencies, and shared engineering conventions for the CyberLab AI monorepo.

## High-Level System Overview

```mermaid
flowchart LR
  Web["Frontend (React + TypeScript + Vite)"] -->|HTTP/JSON| API["Backend API (ASP.NET Core 10)"]
  Mobile["Mobile (Flutter + Dart)"] -->|HTTP/JSON| API
  API --> App["Application Layer"]
  API --> Infra["Infrastructure Layer (EF Core 10)"]
  Infra --> App
  Infra --> Domain["Domain Layer"]
  App --> Domain
  Infra -->|TDS / SQL| SQL[("SQL Server")]
```

## Monorepo Boundaries

- **`backend/`** — Independent .NET 10 solution exposing REST APIs and managing persistence via EF Core 10 and SQL Server.
- **`frontend/`** — Independent React + TypeScript + Vite SPA communicating exclusively with the backend over HTTP/JSON.
- **`mobile/`** — Independent Flutter + Dart application communicating exclusively with the backend over HTTP/JSON.

Each top-level workspace maintains its own dependency lockfiles, `.gitignore`, and `.env.example` so teams and CI pipelines can build, test, and deploy each client or service independently.

## Backend Clean Architecture

The backend follows strict inward-pointing dependency rules:

| Project | Responsibilities | Allowed Project References |
| --- | --- | --- |
| `CyberLabAI.Domain` | Core entities (`BaseEntity`), value objects, domain exceptions, domain events | None |
| `CyberLabAI.Application` | Use cases, CQRS handlers/services, DTOs, validation, persistence abstractions (`IApplicationDbContext`) | `CyberLabAI.Domain` |
| `CyberLabAI.Infrastructure` | `ApplicationDbContext`, EF Core 10 entity configurations, SQL Server provider, migrations, external integrations | `CyberLabAI.Application`, `CyberLabAI.Domain` |
| `CyberLabAI.API` | Composition root (`Program.cs`), REST controllers, middleware, CORS, OpenAPI, health checks | `CyberLabAI.Application`, `CyberLabAI.Infrastructure` |

### Key Backend Conventions
- **Target Framework:** `net10.0` centralized in `backend/Directory.Build.props`.
- **Nullable Reference Types:** Enabled globally (`<Nullable>enable</Nullable>`).
- **EF Core 10:** `ApplicationDbContext` applies `IEntityTypeConfiguration<T>` classes automatically from the `CyberLabAI.Infrastructure` assembly and configures transient SQL Server retry-on-failure.
- **Configuration & Secrets:** `appsettings.json` never stores credentials. Local development uses environment variables, `.env` (untracked), or `dotnet user-secrets`.

## Frontend Architecture (`frontend/`)

- **Build Tool:** Vite + TypeScript (strict mode) + React.
- **Directory Layout:**
  - `src/config/` — Typed access to `VITE_*` environment variables.
  - `src/services/` — HTTP API clients and transport helpers.
  - Future modules will be organized under `src/features/<feature>/`.

## Mobile Architecture (`mobile/`)

- **Framework:** Flutter + Dart with Material 3.
- **Directory Layout:**
  - `lib/app/` — Root application widget, theming, and navigation shell.
  - `lib/core/config/` — Compile-time configuration via `String.fromEnvironment` (`--dart-define` / `--dart-define-from-file`).
  - `lib/features/<feature>/` — Feature-first modules separated into presentation, domain, and data layers as business modules are introduced.

## Shared Conventions

- **Formatting:** Enforced via `.editorconfig` (4 spaces for C#, 2 spaces for TypeScript/JSON/YAML/Dart, LF line endings, UTF-8).
- **Git Hygiene:** `.gitattributes` normalizes line endings; root and subproject `.gitignore` files exclude build outputs (`bin/`, `obj/`, `dist/`, `build/`), dependencies (`node_modules/`, `.dart_tool/`), and secret files (`.env`, `.env.local`, `appsettings.Local.json`).
