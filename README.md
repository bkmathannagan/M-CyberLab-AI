# CyberLab AI

CyberLab AI is a multi-platform monorepo containing the backend API, web frontend, and mobile application.

## Technology Stack

| Layer | Technology |
| --- | --- |
| **Backend** | ASP.NET Core 10, C#, Entity Framework Core 10, SQL Server |
| **Web Frontend** | React, TypeScript, Vite |
| **Mobile** | Flutter, Dart |
| **Local Database** | SQL Server 2022 (Docker Compose) |

## Repository Structure

```text
M-CyberLab-AI/
├── backend/                     # ASP.NET Core 10 Clean Architecture solution
│   ├── CyberLabAI.slnx
│   ├── Directory.Build.props
│   ├── .env.example
│   ├── src/
│   │   ├── CyberLabAI.Domain/           # Entities, value objects, domain primitives
│   │   ├── CyberLabAI.Application/      # Use cases, interfaces, DI registration
│   │   ├── CyberLabAI.Infrastructure/   # EF Core 10 DbContext, SQL Server, migrations
│   │   └── CyberLabAI.API/              # HTTP controllers, OpenAPI, CORS, health checks
│   └── tests/
│       ├── CyberLabAI.Domain.Tests/
│       ├── CyberLabAI.Application.Tests/
│       └── CyberLabAI.API.Tests/
├── frontend/                    # React + TypeScript + Vite web application
│   ├── .env.example
│   └── src/
├── mobile/                      # Flutter + Dart mobile application
│   ├── .env.example
│   ├── lib/
│   └── test/
├── docs/
│   └── DEVELOPMENT_SETUP_CHECKLIST.md
├── docker-compose.yml           # Local SQL Server container
├── ARCHITECTURE.md              # Architecture & dependency rules
├── .editorconfig                # Cross-language formatting conventions
├── .gitattributes               # Cross-platform line ending rules
└── .env.example                 # Root environment template
```

## Quick Start

### 1. Environment Variables

Copy the example templates before running services locally (never commit `.env` files):

```bash
cp .env.example .env
cp backend/.env.example backend/.env
cp frontend/.env.example frontend/.env.local
cp mobile/.env.example mobile/.env
```

### 2. SQL Server (Docker)

```bash
docker compose up -d sqlserver
```

### 3. Backend (ASP.NET Core 10)

```bash
cd backend
dotnet restore CyberLabAI.slnx
dotnet build CyberLabAI.slnx
dotnet test CyberLabAI.slnx
dotnet run --project src/CyberLabAI.API
```

Health endpoints:
- `GET http://localhost:5000/health`
- `GET http://localhost:5000/api/health`

### 4. Frontend (React + TypeScript + Vite)

```bash
cd frontend
npm install
npm run dev
```

### 5. Mobile (Flutter + Dart)

```bash
cd mobile
flutter pub get
flutter analyze
flutter test
flutter run --dart-define-from-file=.env
```

## Documentation

- [ARCHITECTURE.md](./ARCHITECTURE.md) — System architecture, Clean Architecture boundaries, and conventions
- [DATABASE_DESIGN.md](./DATABASE_DESIGN.md) — SQL Server schema, ASP.NET Core Identity, auditing, and role seeding
- [docs/DATABASE_INITIALIZATION.md](./docs/DATABASE_INITIALIZATION.md) — Secure SQL Server setup, migrations, and seeding commands
- [docs/DEVELOPMENT_SETUP_CHECKLIST.md](./docs/DEVELOPMENT_SETUP_CHECKLIST.md) — Onboarding and environment verification checklist
