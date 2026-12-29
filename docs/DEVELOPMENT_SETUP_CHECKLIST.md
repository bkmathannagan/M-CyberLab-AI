# CyberLab AI — Development Setup Checklist

Use this checklist when onboarding a new developer workstation or validating a CI/dev environment.

## 1. Prerequisites & Toolchains

- [ ] **Git** installed and configured (`git --version`)
- [ ] **.NET 10 SDK** installed (`dotnet --info` shows `10.0.x`)
- [ ] **Node.js 22+ & npm** installed (`node -v`, `npm -v`)
- [ ] **Flutter & Dart SDK** installed (`flutter --version`, `flutter doctor`)
- [ ] **SQL Server 2022** available via Docker (`docker --version`, `docker compose version`) or local SQL Server instance
- [ ] *(Optional for migrations)* **EF Core CLI** installed (`dotnet tool install --global dotnet-ef --version 10.0.*`)

## 2. Environment Configuration

- [ ] Copy `.env.example` → `.env` and set a strong `SQLSERVER_SA_PASSWORD`
- [ ] Copy `backend/.env.example` → `backend/.env` (or configure `dotnet user-secrets` in `backend/src/CyberLabAI.API`)
- [ ] Copy `frontend/.env.example` → `frontend/.env.local`
- [ ] Copy `mobile/.env.example` → `mobile/.env`
- [ ] Verify `git status` does **not** track any `.env` or `.env.local` files

## 3. Database Setup

- [ ] Start local SQL Server: `docker compose up -d sqlserver`
- [ ] Confirm SQL Server container is healthy: `docker compose ps`

## 4. Backend Verification

- [ ] Restore & build solution:
  ```bash
  cd backend
  dotnet build CyberLabAI.slnx
  ```
- [ ] Run backend tests:
  ```bash
  dotnet test CyberLabAI.slnx
  ```
- [ ] Run API and verify `GET http://localhost:5000/api/health` returns `200 OK`:
  ```bash
  dotnet run --project src/CyberLabAI.API
  ```

## 5. Frontend Verification

- [ ] Install dependencies:
  ```bash
  cd frontend
  npm install
  ```
- [ ] Run TypeScript & production build check:
  ```bash
  npm run build
  ```
- [ ] Start dev server and verify UI loads at `http://localhost:5173`:
  ```bash
  npm run dev
  ```

## 6. Mobile Verification

- [ ] Resolve dependencies:
  ```bash
  cd mobile
  flutter pub get
  ```
- [ ] Run static analysis:
  ```bash
  flutter analyze
  ```
- [ ] Run widget tests:
  ```bash
  flutter test
  ```

## 7. Editor & Git Conventions

- [ ] Install recommended extensions from `.vscode/extensions.json`
- [ ] Confirm EditorConfig plugin is active so `.editorconfig` rules apply automatically
