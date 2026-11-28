# UserManagement

API REST para registrar, consultar y listar usuarios. Es el primer servicio de una serie de proyectos de aprendizaje de arquitectura backend (Auth con Redis, Core Transactional con Kafka, Docker, Nginx y Kubernetes).

> **Objetivo:** proyecto de aprendizaje. Prioriza entender cada decisión de diseño sobre la velocidad.

## Stack

- .NET 10, ASP.NET Core Web API
- Entity Framework Core 10 + PostgreSQL (Npgsql)
- Swagger (Swashbuckle) y Serilog
- xUnit, Moq y FluentAssertions
- Docker y Docker Compose

## Arquitectura

Clean Architecture con CQRS, DDD ligero y Result Pattern. El Mediator es propio (sin MediatR) para entender cómo funciona internamente.

```mermaid
flowchart TD
    API["UserManagement.Api<br/>Controllers, Middlewares, Mappers"]
    APP["UserManagement.Application<br/>Commands, Queries, Handlers, Mediator"]
    DOM["UserManagement.Domain<br/>Entities, Value Objects, Result, Interfaces"]
    INF["UserManagement.Infrastructure<br/>EF Core, Repositories, UnitOfWork"]
    CON["UserManagement.Contracts<br/>Request y Response DTOs"]

    API --> APP
    API --> CON
    API --> INF
    APP --> DOM
    INF --> APP
    INF --> DOM
```

`Domain` no depende de ningún framework. `Infrastructure` implementa las interfaces definidas en `Domain`, lo que invierte la dependencia.

### Flujo de `GET /api/users`

```mermaid
sequenceDiagram
    participant C as Cliente
    participant U as UsersController
    participant S as ISender (Mediator)
    participant H as GetUsersHandler
    participant R as IUserRepository
    participant DB as PostgreSQL

    C->>U: GET /api/users
    U->>S: Send(GetUsersQuery)
    S->>H: Handle(query)
    H->>R: GetAllAsync()
    R->>DB: SELECT (AsNoTracking)
    DB-->>R: filas
    R-->>H: Users
    H-->>S: GetUsersResult[]
    S-->>U: GetUsersResult[]
    U-->>C: 200 OK, UserResponse[]
```

El Domain nunca sale hacia la API: `User` pasa a `GetUsersResult` (Application) y luego a `UserResponse` (Contracts).

### Modelo de datos

```mermaid
erDiagram
    USERS {
        uuid Id PK
        string FirstName
        string LastName
        string SecondLastName
        string NumberDocument
        string Email
        date BirthDate
        string Status
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
```

### Estados del usuario

```mermaid
stateDiagram-v2
    [*] --> Active: TryCreate
    Active --> Inactive: Deactivate()
    Inactive --> Active: Activate()
```

## Endpoints

| Método | Ruta | Descripción | Respuestas |
|---|---|---|---|
| POST | `/api/users` | Registra un usuario | 201, 400 |
| GET | `/api/users/{id}` | Obtiene un usuario por Id | 200, 404 |
| GET | `/api/users` | Lista todos los usuarios | 200 (lista vacía `[]` si no hay) |

Reglas de negocio al registrar: documento único, email único y edad mínima de 18 años.

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Herramienta de EF Core: `dotnet tool install --global dotnet-ef`

## Ejecutar todo con Docker (API + PostgreSQL)

1. Crear el archivo de variables:

```bash
cp .env.example .env
```

En PowerShell: `Copy-Item .env.example .env`

2. Levantar PostgreSQL y esperar a que esté `healthy`:

```bash
docker compose up -d postgres
docker compose ps
```

3. Aplicar migraciones desde la máquina local:

```bash
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

4. Levantar la API:

```bash
docker compose up -d --build
```

5. Abrir Swagger en http://localhost:8080

La API dentro de Docker se conecta a la BD con `Host=postgres` (nombre del servicio en la red de Compose) mediante la variable `ConnectionStrings__DefaultConnection` definida en `docker-compose.yml`.

Puertos: API en 8080 (Docker) y 5001 (Visual Studio). PostgreSQL en 5432.

## Cómo levantar el proyecto

### 1. Clonar y configurar variables

```bash
git clone https://github.com/IVladiZI/user-management.git
cd user-management
cp .env.example .env
```

En Windows PowerShell, copia el archivo de variables con:

```powershell
Copy-Item .env.example .env
```

Edita `.env` y define una contraseña.

### 2. Levantar PostgreSQL con Docker Compose

```bash
docker compose up -d
docker compose ps
```

Espera a que el estado del servicio sea `healthy`.

### 3. Configurar la cadena de conexión

Agrega la sección `ConnectionStrings` al objeto JSON existente en `src/UserManagement.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=usermanagement;Username=postgres;Password=<tu_password>"
  }
}
```

Usa los mismos valores que en `.env`.

### 4. Crear las tablas (migraciones)

```bash
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

### 5. Ejecutar la API

```bash
dotnet run --project src/UserManagement.Api
```

En el perfil de desarrollo, Swagger queda disponible en `https://localhost:5001`.

### 6. Ejecutar los tests

```bash
dotnet test
```

## Comandos útiles de Docker

| Acción | Comando |
|---|---|
| Ver contenedores | `docker ps` / `docker ps -a` |
| Ver logs | `docker compose logs -f postgres` (salir con `Ctrl+C`) |
| Detener | `docker compose stop` |
| Iniciar | `docker compose start` |
| Bajar contenedor (conserva datos) | `docker compose down` |
| Bajar y borrar datos | `docker compose down -v` |
| Entrar a psql | `docker exec -it usermanagement-postgres psql -U postgres -d usermanagement` |

## Migraciones de EF Core

Mantén sincronizados el modelo C#, las migraciones y la base de datos real.

```bash
dotnet ef migrations add <NombreMigracion> --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

## Decisiones de diseño

- **Entidad `User`:** el estado cambia solo con `Activate()` y `Deactivate()`, nunca asignando `Status`.
- **Result Pattern:** `User.TryCreate(...)` devuelve `Result` en lugar de lanzar excepciones por validaciones esperadas.
- **Fechas en UTC:** `DateTimeOffset.UtcNow`. PostgreSQL `timestamptz` normaliza el valor a UTC.
- **Listas vacías:** `GET /api/users` devuelve `200 []`. Un recurso inexistente devuelve `404`.
- **Búsqueda futura con POST:** los datos sensibles (documento, email) no deben viajar en la URL por los logs y proxies.
- **Baja lógica:** los usuarios no se borran, se desactivan.
- **Sin cuentas ni credenciales aquí:** esos dominios irán en servicios separados.

## Roadmap

```mermaid
flowchart LR
    A["UserManagement<br/>(este repo)"] --> B["Auth Service<br/>JWT + Redis"]
    A -. "eventos" .-> C["Core Transactional<br/>Cuentas y transferencias"]
    B --> C
    N["Nginx<br/>API Gateway"] --> A
    N --> B
    N --> C
    C --> K["Kafka"]
    K --> M["Movements / Notifications"]
```

- [x] Registrar usuario
- [x] Obtener usuario por Id
- [x] Listar usuarios
- [ ] Dockerfile de la API y Compose completo (API + PostgreSQL)
- [ ] Auth Service (JWT, Refresh Tokens, Redis)
- [ ] Core Transactional (Kafka, Outbox)
- [ ] Nginx y Kubernetes
