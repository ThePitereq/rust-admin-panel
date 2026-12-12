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
- [x] Plugin performance (batching, bounded queue, retries), idempotent ingest (`eventId`), `WipeId`
- [x] Steam login, `Admin` / `Player` roles, public portal split from the private admin host, account deletion
- [x] Map foundation (map image, coordinate transform, public map with monuments)
- [x] Live player positions (10 s), per-viewer filtering, opt-out toggles for self and sleepers
- [ ] Public events map (monument crate counts, cargo ship icon, Chinook crate)
- [x] Server FPS and player count on the map, player inventory popup
- [ ] Movement heatmap
- [ ] Generic module channel and plugin integrations (Virtual Quarries, Monument Mutations, Shoppy Stock, Item Bank)
- [x] Chat window with joins and disconnects
- [x] Skin catalogue and item condition in the inventory
- [x] Cupboard map (owned cupboards, remaining decay time)
- [ ] RUST-themed style and mobile layout
- [ ] Hardening (CD through GHCR, restore test, load test, privacy documentation)

## Tech stack

**Backend:** ASP.NET Core (.NET 10), EF Core 10 with Npgsql, PostgreSQL 18, JWT bearer auth, Serilog, OpenAPI

**Frontend:** React 18, TypeScript, Vite, React Router, TanStack Query, axios, Tailwind CSS 4

**Tests and tooling:** xUnit, FluentAssertions, Moq, Testcontainers, Docker Compose, GitHub Actions

**AI assistance:** Claude Code, used for Tailwind CSS styling, website layout, bug hunting, documentation and descriptions, and speeding up repetitive work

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
├─ RustPanelAPI.cs                      # the RUST server plugin (Carbon/Oxide)
├─ docker-compose.yml                   # PostgreSQL for local development
├─ docker-compose.prod.yml              # production stack (web, api, db)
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
| `Admin:SteamIds` | SteamIDs that get the `Admin` role after signing in through Steam |
| `Frontend:BaseUrl` | Address of the web app, where the API redirects after the Steam sign-in |
| `Ingest:ApiKey` | Key the RUST plugin sends in the `X-Api-Key` header |
| `Steam:ApiKey` | Optional Steam Web API key, used to fetch player avatars; without it the default avatar is shown |
| `Assets:StoragePath` | Folder for files the API downloads (map images, avatars...), default `data/assets` |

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

Open `http://localhost:5173` and sign in through Steam with an account listed in `Admin:SteamIds`.
The Vite dev server proxies `/api` to the API, so no CORS setup is needed.

### 6. Feed it some data

`api/RustAdminPanel/RustAdminPanel.Api/ingest-test.http` contains ready-made requests that simulate the plugin
(set the API key at the top of the file). They can be run from Rider's HTTP client.
`auth-test.http` covers the read endpoints (paste a token from the panel's local storage at the top of the file).

## API overview

| Method | Path | Auth | Description |
|---|---|---|---|
| GET | `/api/auth/steam/login` | none | Redirect to the Steam sign-in page |
| GET | `/api/auth/steam/callback` | Steam | Create or update the account, redirect to the panel with a one-time code |
| POST | `/api/auth/steam/exchange` | one-time code | Exchange the code for a JWT |
| POST | `/api/ingest/events` | API key | Batch of player events (up to 500) |
| POST | `/api/ingest/inventory` | API key | Inventory snapshot of one player |
| POST | `/api/ingest/inventories` | API key | Batch of inventory snapshots (up to 50) |
| POST | `/api/ingest/status` | API key | Server status sample (online, sleepers), upserts wipe info (map size, seed, URL) |
| POST | `/api/ingest/chat` | API key | Global chat messages from the game |
| GET | `/api/ingest/chat/pending` | API key | Messages written on the website, each returned once |
| GET | `/api/chat` | none | Recent chat, joins and disconnects of the current wipe |
| POST | `/api/chat` | JWT | Send a message to the game (only for players who played on the server, rate limited) |
| POST | `/api/ingest/markers` | API key | Add or move map markers (up to 500), each with a lifetime |
| POST | `/api/ingest/markers/remove` | API key | Remove markers by type and key |
| GET | `/api/map` | none | Current map: wipe, size and the address of the stored image (null until downloaded) |
| GET | `/api/map/markers` | optional JWT | Markers of the current wipe the viewer may see (`adminMode=false` shows an admin the player view) |
| GET | `/api/map/players/{steamId}/inventory` | JWT | Latest inventory in the current wipe, for admins or the player themselves |
| GET | `/api/assets/{kind}/{key}` | none | A stored file (`map/<wipeId>`, `avatar/<steamId>`), cached by the browser |
| GET | `/api/players` | JWT | Paged list, `search`, `page`, `pageSize` |
| GET | `/api/players/{id}` | JWT | Player profile with the 50 latest events |
| GET | `/api/players/{id}/inventory` | JWT | Latest inventory snapshot |
| GET | `/api/stats/overview` | JWT | Dashboard counters |
| GET | `/api/health` | none | Liveness check |

## Design notes

- **Flexible event data.** Each event has a fixed envelope (player, type, time) and a free-form JSON `data`
  field stored as `jsonb`. New data can be added in the plugin without changing the API. The panel renders known
  event types nicely and shows unknown ones as raw JSON.
- **SteamID handling.** SteamIDs are stored as `bigint` in the database and `long` in the backend. API responses
  return them as strings, because JavaScript cannot represent 64-bit integers exactly.
- **Timestamps** are stored as `timestamptz`, so the plugin should send UTC times (ISO 8601 with a `Z` suffix).
- **Downloaded files (assets).** External files (map image, later avatars and item icons) are fetched once by
  the API and served from its own storage, so visitors never contact the game's file server (that also keeps the
  CSP closed to outside hosts). `IAssetService.Request(kind, key, url)` downloads the file in the background unless
  it is already on disk; the file itself is the only state (no database table). A failed download is logged and
  tried again on the next request, which for the map is the next status sample. A stored file is never replaced, so
  the key must change when the content changes. The URL comes from the plugin, so each kind has a policy in
  `AssetPolicies` (https only, listed hosts, size limit, JPEG/PNG checked by file signature, no redirects, cache
  time). Collecting a new kind of file means adding an `AssetKind` value and one policy entry.
- **Map markers.** Everything on the map is one table keyed by `(Type, Key)` holding the latest state. The plugin
  re-sends a marker to move it and keep it alive; once `lifetimeSeconds` passes without an update it is no longer
  returned (0 = until removed or the wipe ends). The web app picks the look from the type (`markerStyles.ts`).
  Until team and friend visibility exists, `Player` and `Sleeper` markers are returned only to admins and to the
  player themselves.
- **Skins.** The inventory only stores the skin id. When an inventory is ingested or opened, unknown ids are looked up
  once in the background through Steam's `GetPublishedFileDetails` (no key needed). The title goes to `SkinInfos` and
  the preview picture is downloaded as an `ItemSkin` asset (never the skin package itself). Ids Steam does not know
  (skins that come with the game) keep the plain item icon and are asked again after a day.
- **Chat.** Only the global channel, readable by anyone, writing needs a sign-in. Both directions are polled every 2 seconds: the
  plugin posts game messages and fetches web ones. Rich-text tags are removed, web messages older than a minute are
  not delivered.
- **Two kinds of auth.** The plugin uses a static API key, the panel uses a short-lived JWT obtained by
  signing in through Steam (one-time code exchange, so the token never appears in a URL).

## Roadmap

The panel is being turned from a single-admin tool into a portal for every player on the server (PVE),
signed in with Steam. Planned milestones, in order:

| # | Milestone | Scope |
|---|---|---|
| M8 | Plugin performance and data model | Event queue with batching (one request in flight, bounded queue, retries only on 5xx, drop on 4xx), client-generated `eventId` with a unique index (idempotent ingest), `WipeId` on all data, plugin/API contract versioning |
| M9 | Steam login, roles, public/private split | Steam OpenID, roles `Admin` / `Player`, admin SteamID allow-list, one-time code exchanged for a JWT, public portal host separated from the private admin and ingest host, rate limiting, account and data deletion |
| M11 | Map foundation | Map image uploaded by the plugin and cached, coordinate transform, public empty map with monuments (Leaflet, `CRS.Simple`) |
| M12 | Live positions | Positions every 10 s, server-side per-viewer filtering, SignalR push, opt-out toggles for own position and for sleepers, admins see everyone, Steam avatars (done: looked up at most daily, stored and served by the API) |
| M13 | Public events map | Click a monument to see its current crate count, cargo ship icon, Chinook crate marker (no airdrops) |
| M15 | Movement heatmap | Positions aggregated into a coarse grid per wipe by a background service, heatmap overlay on the map |
| M16 | Generic module channel and integrations | `POST /api/ingest/modules/{name}` (latest state as `jsonb`): Virtual Quarries (15 min), Monument Mutations (on create, with disposal time), Shoppy Stock (prices and banks public, player currencies private), Item Bank (5 min, owner and admins only) |
| M17 | Chat | SignalR, rich-text tag sanitising, length and rate limits, joins and disconnects shown in the window |
| M18 | Inventory module | Real slot layout, backpack button, item icons, skin ID catalogue with display names (optional name prefix for sorting custom items), `item.text` |
| M19 | Cupboard map | Owned tool cupboards with remaining decay time, visible to the owner, authorised players and admins |
| M20 | RUST-themed style, mobile layout | Visual rework, responsive layout, optional PWA (can run in parallel after M9) |
| M21 | Hardening | CD through GHCR, backup restore test, load test (positions, chat), privacy and retention documentation, deletion covering all new data |

Dependencies: `M8 -> M9`, `M9 -> M11 -> M12 -> M15`, `M16 -> M13, M19`.
The generic module channel (M16) can be built earlier if M13 starts first.

## Visibility and privacy rules

Decided so far (they drive the authorisation model, so every position-related feature must follow them):

- **Public visitors** see only an empty map and public events. No positions, bases or inventories; only the names of players who are online.
- **Default is visible.** A player does not need a panel account to appear on the map of the people allowed to see them.
  Because such players never signed up, they must be able to opt out in game (a plugin chat command), and the panel
  offers the same toggle after login.
- **Who can see whom.** Player A sees player B only if B is A's team mate (taken from RUST) or A and B are
  **mutual friends** in the plugin (both have added each other). A one-way friendship shows nothing.
- **The plugin decides, the API enforces.** The plugin sends a "who may see me" relation snapshot whenever it changes,
  and the API filters positions on the server for every viewer. The client never receives data it may not show.
- **Admins** see everyone, but only through the private admin host.
- **Sleepers are hidden by default.** A button on the map page shows them for the viewer. The same visibility rules
  as for online players apply (team mates and mutual friends only, admins see everyone), so the button never
  reveals anyone the viewer is not allowed to see.
- **Private data:** Item Bank contents and player currencies are visible only to the owner and admins; tool cupboards
  only to the owner, authorised players and admins.
- **Heatmap** uses a coarse grid with a minimum player count per cell and ignores players who opted out.
- **Deletion:** a player can delete their account and all linked data. Each milestone that adds data must extend the deletion.
- **Not planned:** notifications and multi-account detection.

## Deployment

Production runs `docker-compose.prod.yml` (web, api, db) on a single Linux container behind
[Nginx Proxy Manager](https://nginxproxymanager.com/) (NPM), which terminates TLS. The RUST server runs on another
machine in the same private network.

```
Browsers ──HTTPS──> rust.<domain> ─────────┐
                                           ├──> NPM ──HTTP──> web (nginx) ──> /api/* ──> api ──> db
RUST plugin ─HTTPS─> rust-ingest.<domain> ─┘     (TLS)          static files
                    (private DNS, game server only)
```

### Two host names

The panel and the ingest are published under separate names, so the ingest is never reachable from the internet.

| Host | Used by | DNS | NPM rules |
|---|---|---|---|
| `rust.<domain>` | browsers | public address | public; `/api/ingest/` returns 403 |
| `rust-ingest.<domain>` | RUST plugin | private address of NPM, not proxied by Cloudflare | access list: game server only; everything except `/api/ingest/` and `/api/health` returns 404 |

An `allow <game server IP>` rule on the public host would not work: traffic from the game server to the public
address comes back through hairpin NAT (or through Cloudflare) with a different source address.

Both proxy hosts point to the `web` container (`WEB_BIND:WEB_PORT`). Advanced configuration in NPM:

```nginx
# rust.<domain>
client_max_body_size 10m;
location ^~ /api/ingest/ { return 403; }
```

```nginx
# rust-ingest.<domain>
client_max_body_size 10m;
location ~ ^/(?!api/ingest/|api/health$) { return 404; }
```

`/api/health` must stay open on the ingest host, because the plugin checks it on start and enables sending only
after a `200`.

If the public host goes through the Cloudflare proxy, NPM must restore the client address with
`real_ip_header CF-Connecting-IP` and `set_real_ip_from` for every range listed on
<https://www.cloudflare.com/ips/>. Without it the rate limiter sees Cloudflare instead of the users.

### Environment

`docker-compose.prod.yml` reads its secrets from `.env` next to it (git-ignored, `chmod 600`). Start from
`.env.example`:

| Variable | Meaning |
|---|---|
| `POSTGRES_PASSWORD` | Database password |
| `JWT_KEY` | JWT signing key, at least 32 characters |
| `INGEST_API_KEY` | Key the plugin sends in `X-Api-Key` |
| `WEB_BIND`, `WEB_PORT` | Address and port the `web` container listens on (reached by NPM) |
| `TRUSTED_PROXY` | NPM address as CIDR, trusted for `X-Forwarded-*` together with the Docker network |
| `FRONTEND_URL` | Public panel address, e.g. `https://rust.<domain>` (Steam sign-in redirects here) |
| `STEAM_API_KEY` | Optional, for player avatars (https://steamcommunity.com/dev/apikey) |
| `ADMIN_STEAM_ID` | SteamID of the administrator (more admins: `Admin__SteamIds__1`, ... in compose) |

The server needs outbound HTTPS to `steamcommunity.com`, because the API verifies every Steam sign-in there.

### Updating

```bash
cd /opt/rustpanel
# back up the database first, always before a release with a new migration
docker compose -f docker-compose.prod.yml exec -T db pg_dump -U postgres adminpanel > backup-$(date +%F).sql
git pull
docker compose -f docker-compose.prod.yml --env-file .env up -d --build
docker compose -f docker-compose.prod.yml ps
docker image prune -f
```

Downloaded files live in the `assets` Docker volume (`/app/data`). They can always be fetched again from their
source URLs, so the volume is not critical to back up.

Migrations are applied by the API on start (`Database__MigrateOnStartup`). Changing an already deployed migration
is not allowed; add a new one instead.

### Plugin

`RustPanelAPI.cs` goes to the RUST server's plugin folder. In its config set `API URL` to
`https://rust-ingest.<domain>` (no trailing slash) and `API Key` to the value of `INGEST_API_KEY`.

## Tests

```powershell
dotnet test api/RustAdminPanel/RustAdminPanel.sln
```

The tests start a throwaway PostgreSQL container with Testcontainers, so Docker must be running. Older Docker
versions may require `DOCKER_API_VERSION` to be set (for example `1.43`).

## Continuous integration

`.github/workflows/ci.yml` runs on every push to `main` and on pull requests: it builds and tests the API
and lints and builds the web app.
