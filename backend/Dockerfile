# Multi-stage Dockerfile for CyberLab AI ASP.NET Core 10 API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/CyberLabAI.slnx backend/
COPY backend/Directory.Build.props backend/
COPY backend/src/CyberLabAI.Domain/CyberLabAI.Domain.csproj backend/src/CyberLabAI.Domain/
COPY backend/src/CyberLabAI.Application/CyberLabAI.Application.csproj backend/src/CyberLabAI.Application/
COPY backend/src/CyberLabAI.Infrastructure/CyberLabAI.Infrastructure.csproj backend/src/CyberLabAI.Infrastructure/
COPY backend/src/CyberLabAI.API/CyberLabAI.API.csproj backend/src/CyberLabAI.API/

RUN dotnet restore backend/src/CyberLabAI.API/CyberLabAI.API.csproj

COPY backend/src/ backend/src/
RUN dotnet publish backend/src/CyberLabAI.API/CyberLabAI.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "CyberLabAI.API.dll"]
