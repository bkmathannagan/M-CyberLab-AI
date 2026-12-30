# CyberLab AI — Database Initialization Guide

This guide explains how to configure a secure SQL Server connection, apply EF Core 10 migrations, seed default roles, and verify the **CyberLabAI** database.

## 1. Prerequisites

- **.NET 10 SDK** (`dotnet --info`)
- **Docker + Docker Compose** (or an accessible SQL Server 2022 instance)
- Local EF Core CLI tool restored from `backend/.config/dotnet-tools.json`:
  ```bash
  cd backend
  dotnet tool restore
  ```

## 2. Configure Secure Connection Credentials

Never commit passwords or connection strings into `appsettings.json` or Git.

### Option A: Local `.env` + Docker Compose SQL Server
1. Copy the root template and set a strong `SQLSERVER_SA_PASSWORD`:
   ```bash
   cp .env.example .env
   ```
2. Start SQL Server 2022:
   ```bash
   docker compose up -d sqlserver
   docker compose ps
   ```
3. Configure the API connection string via **`dotnet user-secrets`** (recommended for local dev) or an environment variable:
   ```bash
   cd backend/src/CyberLabAI.API
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
     "Server=localhost,1433;Database=CyberLabAI;User Id=sa;Password=<YOUR_STRONG_PASSWORD>;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
   ```

### Option B: Environment Variable (CI / Containers / Production)
```bash
export ConnectionStrings__DefaultConnection="Server=<HOST>,1433;Database=CyberLabAI;User Id=<USER>;Password=<PASSWORD>;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=True"
```

## 3. Apply Migrations & Seed Default Roles

### Option 1: Combined Migration + Role Seeding (Recommended)
Run the API with `--init-db` to apply all pending EF Core migrations and idempotently seed the 6 default roles (`SuperAdmin`, `Admin`, `Instructor`, `Student`, `Professional`, `PublicUser`):

```bash
cd backend
dotnet run --project src/CyberLabAI.API -- --init-db
```

### Optional: Seed One Default User Per Role (Development / Testing)
To also seed one default account for each of the 6 roles (never commit real passwords), set `Seed__EnableDefaultUsers=true` and `Seed__DefaultUserPassword` (min. 12 characters with uppercase, lowercase, digit, and symbol) before running `--init-db`:

```powershell
# PowerShell
$env:Seed__EnableDefaultUsers="true"
$env:Seed__DefaultUserPassword="<YOUR_STRONG_DEV_PASSWORD>"
dotnet run --project src\CyberLabAI.API -- --init-db
```

| Role | Email / Username |
| --- | --- |
| `SuperAdmin` | `superadmin@cyberlab.ai` |
| `Admin` | `admin@cyberlab.ai` |
| `Instructor` | `instructor@cyberlab.ai` |
| `Student` | `student@cyberlab.ai` |
| `Professional` | `professional@cyberlab.ai` |
| `PublicUser` | `public@cyberlab.ai` |

### Option 2: Separate EF Core CLI Migration + Seeding
```bash
cd backend
dotnet ef database update \
  --project src/CyberLabAI.Infrastructure \
  --startup-project src/CyberLabAI.API

dotnet run --project src/CyberLabAI.API -- --init-db
```

## 4. Creating Future Migrations

```bash
cd backend
dotnet ef migrations add <MigrationName> \
  --project src/CyberLabAI.Infrastructure \
  --startup-project src/CyberLabAI.API \
  --output-dir Persistence/Migrations
```

## 5. Verify Tables & Seeded Roles

Using the SQL Server container's `sqlcmd`:

```bash
docker exec cyberlab-ai-sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "$SQLSERVER_SA_PASSWORD" -C -d CyberLabAI \
  -Q "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;"

docker exec cyberlab-ai-sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "$SQLSERVER_SA_PASSWORD" -C -d CyberLabAI \
  -Q "SELECT Name, NormalizedName, IsSystemRole, CreatedBy FROM AspNetRoles ORDER BY Name;"
```
