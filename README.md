# User Management

API REST para registrar, consultar y listar usuarios. Este proyecto es la base de una serie de servicios de aprendizaje sobre arquitectura backend, autenticacion, Docker, mensajeria y despliegue.

> **Objetivo:** practicar las decisiones de arquitectura y entender el flujo completo de una API, no optimizar por velocidad.

## Stack

- .NET 10 y ASP.NET Core
- Entity Framework Core 10 con PostgreSQL
- Clean Architecture con CQRS y un mediator propio
- Result Pattern y entidades de dominio
- Serilog y Swagger
- xUnit, Moq y FluentAssertions
- Docker y Docker Compose

## Arquitectura

```mermaid
flowchart TD
    API["Api - Controllers, filtros, middleware y mappers"]
    APP["Application - comandos, queries y handlers"]
    DOM["Domain - entidades, value objects, interfaces y reglas"]
    INF["Infrastructure - EF Core, repositorios y mediator"]
    CON["Contracts - requests y responses"]

    API --> APP
    API --> CON
    API --> INF
    APP --> DOM
    INF --> APP
    INF --> DOM
```

- `Domain` no depende de los demas proyectos ni de frameworks.
- `Infrastructure` implementa las interfaces declaradas en `Domain`.
- `Application` contiene los casos de uso y no conoce ASP.NET ni PostgreSQL.
- `Api` expone HTTP y transforma los resultados internos en respuestas.
- `Contracts` define el contrato publico de entrada y salida.

### Flujo de solicitud

```mermaid
sequenceDiagram
    participant C as Cliente
    participant API as UsersController
    participant M as ISender
    participant H as Handler
    participant R as IUserRepository
    participant DB as PostgreSQL

    C->>API: Solicitud HTTP
    API->>M: Send(query o command)
    M->>H: Handle(...)
    H->>R: Operacion de repositorio
    R->>DB: SQL mediante EF Core
    DB-->>R: Resultado
    R-->>H: Entidades
    H-->>M: Resultado
    M-->>API: Resultado
    API-->>C: 200, 201, 400 o 404
```

## Modelo de datos

```mermaid
erDiagram
    USERS {
        uuid Id PK
        text FirstName
        text LastName
        text SecondLastName
        text NumberDocument
        text Email
        date BirthDate
        varchar Status
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
```

El usuario se crea en estado `Active`. Los estados disponibles son `Active` e `Inactive`; el cambio se realiza mediante `Activate()` y `Deactivate()`.

```mermaid
stateDiagram-v2
    [*] --> Active: TryCreate
    Active --> Inactive: Deactivate
    Inactive --> Active: Activate
```

## Endpoints

| Metodo | Ruta | Descripcion | Respuesta |
|---|---|---|---|
| `POST` | `/api/users` | Registra un usuario | `201`, `400` |
| `GET` | `/api/users/{id}` | Obtiene un usuario por Id | `200`, `404` |
| `GET` | `/api/users` | Lista todos los usuarios | `200` |

Ejemplo para registrar un usuario:

```json
{
  "name": "Juan",
  "lastName": "Perez",
  "secondLastName": "Lopez",
  "documentNumber": "DOC-123",
  "email": "juan@example.com",
  "birthDate": "2000-01-15"
}
```

Las reglas principales son:

- La persona debe tener al menos 18 anos.
- El numero de documento debe ser unico.
- El email debe ser unico.
- Los usuarios no se eliminan; pasan a estado `Inactive`.

## Requisitos

- .NET 10 SDK
- Docker Desktop
- Herramienta global de EF Core:

```bash
dotnet tool install --global dotnet-ef
```

## Configuracion

Copia el archivo de ejemplo:

```bash
cp .env.example .env
```

En PowerShell:

```powershell
Copy-Item .env.example .env
```

El `.env.example` contiene:

```env
POSTGRES_USER=postgres
POSTGRES_PASSWORD=1234567
POSTGRES_DB=user_management_db
```

Docker Compose usa estos valores para crear PostgreSQL y para construir la cadena de conexion de la API.

Para ejecutar la API fuera de Docker, configura la misma base de datos en `src/UserManagement.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=user_management_db;Username=postgres;Password=1234567"
  }
}
```

La conexion local no debe incluir `Host=postgres`, porque `postgres` solo existe como nombre de servicio dentro de la red de Docker Compose.

## Ejecutar con Docker

Levanta PostgreSQL y espera a que quede saludable:

```bash
docker compose up -d postgres
docker compose ps
```

Aplica las migraciones desde tu maquina:

```bash
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

Construye y levanta la API:

```bash
docker compose up -d --build
```

Swagger y la API quedan disponibles en:

```text
http://localhost:8080
```

## Ejecutar la API localmente

Con PostgreSQL ejecutandose en Docker:

```bash
docker compose up -d postgres
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
dotnet run --project src/UserManagement.Api
```

Las URLs locales se encuentran en `src/UserManagement.Api/Properties/launchSettings.json`:

```text
https://localhost:5001
http://localhost:5000
```

Swagger se sirve desde la raiz mientras el entorno sea `Development`.

## Puertos

| Servicio | Puerto |
|---|---|
| API en Docker | `8080` |
| API local HTTPS | `5001` |
| API local HTTP | `5000` |
| PostgreSQL | `5432` |

## Pruebas

Ejecuta todas las pruebas:

```bash
dotnet test
```

La solucion incluye pruebas de dominio y de application.

## Migraciones de EF Core

Las migraciones estan versionadas en `src/UserManagement.Infrastructure/Data/Migrations`. Deben permanecer sincronizadas con el modelo C#, el `ModelSnapshot` y la base de datos.

Aplicar las migraciones existentes:

```bash
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

Crear una migracion despues de modificar las entidades o su configuracion:

```bash
dotnet ef migrations add <NombreMigracion> --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api --output-dir Data/Migrations
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

Deshacer la ultima migracion solo si todavia no fue aplicada:

```bash
dotnet ef migrations remove --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

Reiniciar la base de datos de desarrollo y conservar el Dockerfile:

```bash
docker compose down -v
docker compose up -d postgres
dotnet ef database update --project src/UserManagement.Infrastructure --startup-project src/UserManagement.Api
```

Reglas:

- No edites una migracion que ya se aplico; crea una nueva.
- No borres la carpeta `Migrations` ni `UserManagementDbContextModelSnapshot.cs`.
- No ejecutes la API antes de que PostgreSQL tenga estado `healthy`.

## Comandos utiles de Docker

| Accion | Comando |
|---|---|
| Ver contenedores | `docker ps` o `docker ps -a` |
| Estado de Compose | `docker compose ps` |
| Logs de la API | `docker compose logs -f api` |
| Logs de PostgreSQL | `docker compose logs -f postgres` |
| Construir y levantar | `docker compose up -d --build` |
| Detener | `docker compose stop` |
| Iniciar | `docker compose start` |
| Bajar contenedores conservando datos | `docker compose down` |
| Bajar contenedores y borrar datos | `docker compose down -v` |
| Ejecutar psql | `docker compose exec postgres psql -U postgres -d user_management_db` |
| Entrar al contenedor de la API | `docker compose exec api sh` |

## Solucion de problemas

| Sintoma | Causa y solucion |
|---|---|
| `28P01: password authentication failed` | La contrasena de PostgreSQL solo se aplica al crear el volumen. Cambiala en `.env`, limpia el volumen con `docker compose down -v` y vuelve a levantar. |
| El puerto `5432` esta ocupado | Revisa `netstat -ano \| findstr :5432`. Deten el PostgreSQL local o publica otro puerto en Compose. |
| `No migrations were found in assembly` | Verifica que `UserManagement.Infrastructure/Data/Migrations` exista y contiene el `ModelSnapshot`. |
| La API de Docker no conecta a PostgreSQL | Dentro de Docker usa `Host=postgres`; fuera de Docker usa `Host=localhost`. |
| Cambie `.env` y no se aplico | Recrea los contenedores con `docker compose up -d`. Si cambio la contrasena, usa `docker compose down -v` para recrear el volumen. |
| Swagger no abre en Docker | `ASPNETCORE_ENVIRONMENT` debe ser `Development`, como esta configurado en Compose. |

## Decisiones de diseno

- `UserStatus` cambia exclusivamente mediante `Activate()` y `Deactivate()`.
- `TryCreate()` devuelve `Result` en lugar de lanzar una excepcion de validacion.
- `Document` y `Email` son value objects del dominio.
- Las fechas de nacimiento usan `DateOnly`; las fechas de auditoria usan `DateTimeOffset`.
- El dominio se transforma a DTOs antes de salir por la API.
- `GET /api/users` devuelve `200` con una lista vacia cuando no existen usuarios.
- `GET /api/users/{id}` devuelve `404` cuando el usuario no existe.

## Roadmap

```mermaid
flowchart LR
    A["User Management"] --> B["Auth Service - JWT y Redis"]
    A -. "eventos" .-> C["Core Transactional"]
    B --> C
    N["API Gateway"] --> A
    N --> B
    N --> C
    C --> K["Kafka"]
    K --> M["Movements y Notifications"]
```

- [x] Registrar usuario
- [x] Obtener usuario por Id
- [x] Listar usuarios
- [x] Dockerfile y Docker Compose
- [ ] Servicio de autenticacion con JWT y Redis
- [ ] Servicio transactional con Kafka y Outbox
- [ ] Nginx y Kubernetes
