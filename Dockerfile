# syntax=docker/dockerfile:1

# ---------- Etapa 1: build (SDK, solo para compilar) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Se copian primero los .csproj para cachear el restore.
# Si solo cambias código (no paquetes), esta capa no se repite.
COPY src/UserManagement.Api/UserManagement.Api.csproj src/UserManagement.Api/
COPY src/UserManagement.Application/UserManagement.Application.csproj src/UserManagement.Application/
COPY src/UserManagement.Contracts/UserManagement.Contracts.csproj src/UserManagement.Contracts/
COPY src/UserManagement.Domain/UserManagement.Domain.csproj src/UserManagement.Domain/
COPY src/UserManagement.Infrastructure/UserManagement.Infrastructure.csproj src/UserManagement.Infrastructure/
RUN dotnet restore src/UserManagement.Api/UserManagement.Api.csproj

# Ahora sí se copia el código y se publica
COPY src/ src/
RUN dotnet publish src/UserManagement.Api/UserManagement.Api.csproj \
    -c Release -o /app/publish --no-restore

# ---------- Etapa 2: runtime (liviana, solo para ejecutar) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Carpeta de logs con permisos para el usuario no-root "app"
RUN mkdir -p /app/Logs && chown app:app /app/Logs

COPY --from=build /app/publish .

USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "UserManagement.Api.dll"]