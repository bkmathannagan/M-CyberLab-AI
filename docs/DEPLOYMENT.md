# CyberLab AI — Production Deployment Guide

## 1. Required Environment Variables

Create a `.env` file (never commit `.env` to Git) with strong secrets:

```dotenv
SQLSERVER_SA_PASSWORD=<strong-sql-sa-password>
JWT_SIGNING_KEY=<at-least-32-character-random-secret>
JWT_ISSUER=CyberLabAI
JWT_AUDIENCE=CyberLabAI.Clients
FRONTEND_PUBLIC_URL=https://cyberlab.yourdomain.com

# Optional SMTP for Password Reset & Email Verification
SMTP_HOST=smtp.yourprovider.com
SMTP_PORT=587
SMTP_USER=no-reply@yourdomain.com
SMTP_PASSWORD=<smtp-secret>

# Optional External LLM for AI Cybersecurity Tutor (falls back to built-in mentor if unset)
AI_TUTOR_ENDPOINT=
AI_TUTOR_API_KEY=
AI_TUTOR_MODEL=cyberlab-mentor-v1
```

## 2. Production Docker Compose

```bash
# Build & launch SQL Server 2022 + ASP.NET Core 10 API + React Nginx SPA
docker compose -f docker-compose.prod.yml up -d --build

# Run EF Core migrations & seed system roles + starter courses/quizzes/labs
docker compose -f docker-compose.prod.yml exec backend dotnet CyberLabAI.API.dll --init-db
```

- Web App: `http://localhost:8080` (place behind TLS termination / Caddy / Nginx / Cloudflare in production).
- API Health: `http://localhost:5000/health`.

## 3. Cloud Run / Container Registry Deployment

Both `backend/Dockerfile` (exposes port `8080`, non-root `appuser`, `/health` check) and `frontend/Dockerfile` (Nginx SPA) are ready for Google Cloud Run, Azure Container Apps, or Kubernetes.
