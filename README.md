# RUST Admin Panel

![CI](https://github.com/ThePitereq/rust-admin-panel/actions/workflows/ci.yml/badge.svg)

A full-stack admin panel for browsing player data from a RUST game server.

A RUST server plugin (C#) sends events and inventory snapshots to this API. The API stores them in
PostgreSQL through EF Core, and a React admin panel reads them back over a JWT-protected REST API.

```
RUST plugin --POST /api/ingest/*--> ASP.NET Core API --EF Core--> PostgreSQL
 (API key)                                |
                      React panel <--GET /api/*-- (JWT)
```

## Status

Work in progress. Implemented so far:

- [x] Solution structure with layered architecture, PostgreSQL via Docker Compose
- [x] Domain model, EF Core mapping and initial migration
- [x] Ingest endpoints protected with an API key
- [x] Admin login (JWT) and read endpoints (players, inventory, stats)
- [x] xUnit tests running against a real PostgreSQL (Testcontainers)
- [x] React panel: login, dashboard, player list with search and paging, player details
- [x] GitHub Actions workflow (build and tests for the API, lint and build for the web app)
- [x] Deployment to a dedicated server (Docker, Nginx reverse proxy, Let's Encrypt)
- [x] The actual RUST plugin that feeds the API (events are simulated with `.http` files for now)

## Tech stack

**Backend:** ASP.NET Core (.NET 10), EF Core 10 with Npgsql, PostgreSQL 18, JWT bearer auth, Serilog, OpenAPI

**Frontend:** React 18, TypeScript, Vite, React Router, TanStack Query, axios, Tailwind CSS 4

**Tests and tooling:** xUnit, FluentAssertions, Moq, Testcontainers, Docker Compose, GitHub Actions

## Repository layout

```
.
├─ api/RustAdminPanel/
│  ├─ RustAdminPanel.Api                # controllers, auth, Program.cs
│  ├─ RustAdminPanel.Application        # DTOs and service interfaces
│  ├─ RustAdminPanel.Domain             # entities and enums
│  ├─ RustAdminPanel.Infrastructure     # DbContext, migrations, service implementations
│  └─ RustAdminPanel.Application.Tests  # xUnit tests
├─ web/                                 # React + Vite + TypeScript app
├─ docker-compose.yml                   # PostgreSQL for local development
└─ .github/workflows/ci.yml             # CI pipeline
```

## Getting started

### Prerequisites

- .NET 10 SDK
- Node.js 26 or newer
- Docker (for the database and for running the tests)
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`

### 1. Database

```powershell
docker compose up -d
```

### 2. Configuration

Copy `api/RustAdminPanel/RustAdminPanel.Api/appsettings.Development.example.json` to
`appsettings.Development.json` in the same folder (it is git-ignored) and fill in:

| Key | Meaning |
|---|---|
| `Jwt:Key` | Signing key for JWT tokens, at least 32 characters |
| `Admin:Username`, `Admin:Password` | The single admin account used to log in to the panel |
| `Ingest:ApiKey` | Key the RUST plugin sends in the `X-Api-Key` header |

Use different values in any non-local environment (environment variables such as `Jwt__Key` work as well).

### 3. Apply migrations

```powershell
cd api/RustAdminPanel
dotnet ef database update -p RustAdminPanel.Infrastructure -s RustAdminPanel.Api
```

### 4. Run the API

```powershell
dotnet run --project RustAdminPanel.Api
```

The API listens on `http://localhost:5115`. In Development the OpenAPI document is served at `/openapi/v1.json`.

### 5. Run the web app

```powershell
cd web
npm install
npm run dev
```

Open `http://localhost:5173` and log in with the admin credentials from your configuration.
The Vite dev server proxies `/api` to the API, so no CORS setup is needed.

### 6. Feed it some data

`api/RustAdminPanel/RustAdminPanel.Api/ingest-test.http` contains ready-made requests that simulate the plugin
(set the API key at the top of the file). They can be run from Rider's HTTP client.
`auth-test.http` covers the login and read endpoints.

## API overview

| Method | Path | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/login` | none | Exchange admin credentials for a JWT |
| POST | `/api/ingest/events` | API key | Batch of player events (up to 500) |
| POST | `/api/ingest/inventory` | API key | Inventory snapshot of one player |
| GET | `/api/players` | JWT | Paged list, `search`, `page`, `pageSize` |
| GET | `/api/players/{id}` | JWT | Player profile with the 50 latest events |
| GET | `/api/players/{id}/inventory` | JWT | Latest inventory snapshot |
| GET | `/api/stats/overview` | JWT | Dashboard counters |
| GET | `/health` | none | Liveness check |

## Design notes

- **Flexible event data.** Each event has a fixed envelope (player, type, time) and a free-form JSON `data`
  field stored as `jsonb`. New data can be added in the plugin without changing the API. The panel renders known
  event types nicely and shows unknown ones as raw JSON.
- **SteamID handling.** SteamIDs are stored as `bigint` in the database and `long` in the backend. API responses
  return them as strings, because JavaScript cannot represent 64-bit integers exactly.
- **Timestamps** are stored as `timestamptz`, so the plugin should send UTC times (ISO 8601 with a `Z` suffix).
- **Two kinds of auth.** The plugin uses a static API key, the panel uses a short-lived JWT obtained by logging in.

## Tests

```powershell
dotnet test api/RustAdminPanel/RustAdminPanel.sln
```

The tests start a throwaway PostgreSQL container with Testcontainers, so Docker must be running. Older Docker
versions may require `DOCKER_API_VERSION` to be set (for example `1.43`).

## Continuous integration

`.github/workflows/ci.yml` runs on every push to `main` and on pull requests: it builds and tests the API
and lints and builds the web app.
