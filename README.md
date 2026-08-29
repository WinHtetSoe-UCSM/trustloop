# TrustLoop — AI-Powered Second-Hand Marketplace

Phase 1 foundation for a full-stack marketplace: Angular UI, ASP.NET Core Web API, PostgreSQL, Identity + JWT.

## Stack

```text
Angular
ASP.NET Core Web API
PostgreSQL
Entity Framework Core
ASP.NET Core Identity
JWT
Docker
```

## Architecture

```text
Angular
   ↓
ASP.NET Core API
   ↓
Services
   ↓
EF Core
   ↓
PostgreSQL
```

## Requirements

- Node.js 18+ (20+ recommended)
- Angular CLI 19+
- .NET SDK 9+
- Docker / Docker Compose

## Repository layout

```text
TrustLoop/
├── frontend/trustloop-web/   # Angular app
├── backend/TrustLoop.Api/     # ASP.NET Core Web API
├── docker-compose.yml
├── .env.example
├── .gitignore
└── README.md
```

## Environment variables

Copy `.env.example` to `.env` and adjust values:

| Variable | Description |
| --- | --- |
| `POSTGRES_DB` | Database name |
| `POSTGRES_USER` | Database user |
| `POSTGRES_PASSWORD` | Database password |
| `POSTGRES_PORT` | Host port mapped to Postgres (default `5433`) |
| `ConnectionStrings__DefaultConnection` | EF Core connection string |
| `JWT__KEY` | JWT signing key (min 32 characters) |
| `JWT__ISSUER` | JWT issuer |
| `JWT__AUDIENCE` | JWT audience |
| `JWT__EXPIRESINMINUTES` | Token lifetime in minutes |
| `AI_API_KEY` | Reserved for later AI features (not used in Phase 1) |

Do not commit `.env` or real secrets.

> **Note:** Host port defaults to `5433` to avoid clashing with a local Postgres already on `5432`. Change `POSTGRES_PORT` if needed.

## Database

Start PostgreSQL:

```bash
docker compose up -d postgres
```

Apply migrations (from the API project):

```bash
cd backend/TrustLoop.Api
dotnet ef database update
```

Create a new migration (when models change):

```bash
dotnet ef migrations add MigrationName
dotnet ef database update
```

Categories are seeded automatically on API startup (Electronics, Phones, Laptops, Furniture, Fashion, Vehicles, Home Appliances, Gaming, Books, Sports, Other).

## Running Backend

```bash
cd backend/TrustLoop.Api
dotnet restore
dotnet run
```

API: [http://localhost:5000](http://localhost:5000)  
Swagger (Development): [http://localhost:5000/swagger](http://localhost:5000/swagger)  
Health: [http://localhost:5000/api/health](http://localhost:5000/api/health)

### Auth endpoints

| Method | Path | Auth |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Public |
| `POST` | `/api/auth/login` | Public |
| `GET` | `/api/auth/me` | Bearer JWT |

## Running Frontend

```bash
cd frontend/trustloop-web
npm install
ng serve
```

App: [http://localhost:4200](http://localhost:4200)

API base URL is configured in `src/environments/environment.ts` as `http://localhost:5000/api`.

### Protected routes

Unauthenticated users are redirected to `/login` for:

- `/sell`
- `/favorites`
- `/messages`
- `/profile`
- `/seller/dashboard`

## CORS

Development CORS allows `http://localhost:4200` with credentials (explicit origin, not `AllowAnyOrigin`).

## Phase 1 scope

Included:

- Project structure and design system
- Auth (register / login / me) with JWT
- Layouts, placeholder feature routes
- Shared UI components
- EF entities, InitialCreate migration, category seed
- Docker Compose Postgres, health checks, Swagger

Not included yet (later phases):

- Product CRUD, favorites, offers, messaging, AI features, seller/admin workflows
