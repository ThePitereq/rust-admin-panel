# RUST Admin Panel

![CI](https://github.com/ThePitereq/rust-admin-panel/actions/workflows/ci.yml/badge.svg)

A full-stack live map for a RUST game server, with extra views for admins.

A RUST server plugin (C#) sends events and inventory snapshots to this API. The API stores them in
PostgreSQL through EF Core, and a single-page React map reads them back over a REST API. Everything happens on that
one page: players, chat, inventories and the account are panels and popups over the map.

```
RUST plugin --POST /api/ingest/*--> ASP.NET Core API --EF Core--> PostgreSQL
 (API key)                                |
                         React map <--GET /api/*-- (public, more with a JWT)
```

## Status

Work in progress. Implemented so far:

- [x] Layered ASP.NET Core API, EF Core with PostgreSQL, Docker Compose
- [x] Ingest endpoints protected with an API key, fed by the Carbon plugin
- [x] Steam sign-in, `Admin` / `Player` roles, account deletion
- [x] Single-page map: map image, monuments, grid, live players, sleepers and tool cupboards
- [x] Server FPS and player counts, player list with search (sleepers for admins)
- [x] Inventory popup with the in-game slot layout, item icons and skin names
- [x] Loot counts in monuments
- [x] Game chat on the website, with joins, disconnects and sending to the game
- [x] xUnit tests against a real PostgreSQL (Testcontainers), GitHub Actions
- [x] Deployment to a dedicated server (Docker, Nginx reverse proxy, TLS)
- [ ] Plugin reliability: reconnect after a failed request, retries, bounded queue, idempotent ingest
- [ ] Visibility between team mates and friends, opting out of the map
- [ ] Cargo ship and Chinook crate markers
- [ ] Movement heatmap
- [ ] Plugin integrations (Virtual Quarries, Monument Mutations, Shoppy Stock, Item Bank)
- [ ] Mobile layout
- [ ] Hardening (CD through GHCR, restore test, load test, privacy documentation)

## Tech stack

**Backend:** ASP.NET Core (.NET 10), EF Core 10 with Npgsql, PostgreSQL 18, JWT bearer auth, Serilog, OpenAPI

**Frontend:** React 18, TypeScript, Vite, TanStack Query, axios, Tailwind CSS 4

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
`auth-test.http` covers the signed-in endpoints (paste a token from the page's local storage at the top of the file).

## API overview

| Method | Path | Auth | Description |
|---|---|---|---|
| GET | `/api/auth/steam/login` | none | Redirect to the Steam sign-in page |
| GET | `/api/auth/steam/callback` | Steam | Create or update the account, redirect to the map with a one-time code |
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
| GET | `/api/assets/{kind}/{key}` | none | A stored file (`map/<wipeId>`, `avatar/<hash>`, `itemskin/<skinId>`), cached by the browser |
| GET | `/api/assets/icon?shortname=` | none | Item icon, downloaded from the Carbon CDN on first use |
| GET | `/api/map/players` | optional JWT | Names of online players; admins also get the sleepers |
| GET | `/api/account` | JWT | Own account |
| DELETE | `/api/account` | JWT | Delete the account and all data linked to it |
| GET | `/api/health` | none | Liveness check |

## Design notes

- **Event data.** Each event has a fixed envelope (player, type, time) and a free-form JSON `data` field stored as
  `jsonb`. The map only uses connects and disconnects (chat lines, when a sleeper was last online).
- **SteamID handling.** SteamIDs are stored as `bigint` in the database and `long` in the backend. API responses
  return them as strings, because JavaScript cannot represent 64-bit integers exactly.
- **Timestamps** are stored as `timestamptz`, so the plugin sends UTC times.
- **Inventories.** Only the latest one is shown, so each player keeps a single snapshot per wipe. Status samples
  older than a day are removed.
- **Ingest.** Events, inventories and status are written one request at a time, so two requests cannot create the
  same player or wipe. Sending the same event batch twice stores it twice.
- **Polling and limits.** The page polls every 3 to 30 seconds. Anonymous answers of the polled endpoints are cached
  for 2 seconds (signed-in requests are never cached), and `/api/map` and `/api/chat` accept 300 requests per 10
  seconds from one address. Sending chat messages and signing in have their own, much lower limits.
- **Downloaded files (assets).** External files (map image, avatars, item icons, skin previews) are fetched by the
  API and served from its own storage, so visitors never contact outside hosts and the CSP stays closed. Every
  `AssetKind` has a policy in `AssetPolicies` (https only, listed hosts, size limit, JPEG/PNG checked by file
  signature, no redirects, cache time). Item icons are requested by shortname only, the API builds the address.
  A stored file is never replaced, so the key must change when the content changes.
- **Map markers.** Everything on the map is one table keyed by `(Type, Key)` holding the latest state. The plugin
  re-sends a marker to move it and keep it alive; once `lifetimeSeconds` passes without an update it is no longer
  returned (0 = until removed or the wipe ends). The web app picks the look from the type (`markerStyles.ts`).
- **Skins.** The inventory only stores the skin id. Unknown ids are looked up in the background through the Steam
  Web API (with `Steam:ApiKey` also unlisted items are found). The title goes to `SkinInfos` and the preview picture
  is downloaded as an `ItemSkin` asset, never the skin package itself.
- **Chat.** Only the global channel. Anyone can read it; writing needs a sign-in and at least one visit to the game
  server. The plugin posts game messages and fetches web ones every 2 seconds. Web messages older than a minute are
  not delivered. In-game mutes do not apply to web messages yet.
- **Two kinds of auth.** The plugin uses a static API key, the website a JWT obtained by signing in through Steam
  (one-time code exchange, so the token never appears in a URL). Tokens cannot be revoked before they expire.

## Visibility and privacy

- **Everyone** sees the map, monuments and their loot, server statistics, the game chat with joins and disconnects,
  and the names, SteamIDs and avatars of online players.
- **Signed-in players** additionally see their own position, sleeper, cupboards and inventory.
- **Admins** see all positions, sleepers, cupboards and inventories. The "Admin mode" switch shows them the player
  view. The role comes from `Admin:SteamIds` and works on any host the site is served from.
- **The API enforces it.** Positions and inventories a viewer may not see are never sent to the browser.
- **Deletion:** a player can delete their account and the data linked to it. New data is collected again if they keep
  playing.
- **Storage in the browser:** short-lived cookies during the Steam sign-in, then the session token and interface
  preferences in local storage. No analytics or advertising.

## Roadmap

| Milestone | Scope |
|---|---|
| Plugin reliability | Reconnect after errors, retries, bounded queue, `eventId` with a unique index |
| Team and friend visibility | Team mates (from RUST) and mutual friends see each other; players can opt out |
| Events map | Cargo ship and Chinook crate markers |
| Heatmap | Positions aggregated into a coarse grid per wipe |
| Integrations | Virtual Quarries, Monument Mutations, Shoppy Stock, Item Bank |
| Mobile layout | Responsive panels and popups |
| Hardening | CD through GHCR, backup restore test, load test, data retention |

## Customising

These files in `web/public/` belong to whoever runs the site. They are git-ignored, so an update never overwrites them.

| File | Purpose |
|---|---|
| `config.json` | `{ "title": "Rust Server Map" }`, shown in the header and on the browser tab |
| `logo.png` | Your logo (header and favicon). Without it `logo_template.png` is used |
| `terms.txt`, `privacy.txt` | Texts of the footer popups |

`config.json`, `terms.txt` and `privacy.txt` are created with placeholders by `npm run dev` and `npm run build`.
The production files are part of the `web` image, so rebuild it after changing them
(`docker compose -f docker-compose.prod.yml --env-file .env up -d --build web`).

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
