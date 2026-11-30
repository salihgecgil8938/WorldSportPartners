# WorldSportPartners

World-wide sport partner matching platform. First sport: **Table Tennis**.

Monorepo skeleton (Vue + PrimeVue SPAs, .NET clean architecture, YARP gateway, OpenIddict identity, PostgreSQL + EF Core).

## Repository layout

```
/
  apps/web/                 # User SPA (Vue + PrimeVue)
  apps/admin/               # Admin SPA (Vue + PrimeVue)
  services/gateway/         # YARP reverse proxy
  services/identity/        # OpenIddict + ASP.NET Identity
  services/api/             # Partner / profile / messaging API
  src/
    WorldSportPartners.Domain/
    WorldSportPartners.Application/
    WorldSportPartners.Infrastructure/   # EF Core + PostgreSQL
  docs/                     # Architecture summary
  WorldSportPartners.sln
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/) + npm
- [PostgreSQL 15+](https://www.postgresql.org/) (optional for early skeleton; API falls back to seed data)

## Quick start

### 1. Clone & restore

```bash
git clone https://github.com/salihgecgil8938/WorldSportPartners.git
cd WorldSportPartners
dotnet restore WorldSportPartners.sln
```

### 2. PostgreSQL (optional)

Create databases and set connection strings in:

- `services/api/appsettings.json` → `ConnectionStrings:Default`
- `services/identity/appsettings.json` → `ConnectionStrings:Default`

Default:

```
Host=localhost;Port=5432;Database=worldsportpartners;Username=postgres;Password=postgres
```

Identity uses `worldsportpartners_identity` by default.

Or with Docker:

```bash
docker compose up -d
```

### 3. Run backend services

```bash
# Terminal 1 — API (http://localhost:5100)
dotnet run --project services/api

# Terminal 2 — Identity (http://localhost:5200)
dotnet run --project services/identity

# Terminal 3 — Gateway / YARP (http://localhost:5000)
dotnet run --project services/gateway
```

Health checks:

- Gateway: http://localhost:5000/health
- API: http://localhost:5100/health
- Identity: http://localhost:5200/health
- Sports (seed fallback): http://localhost:5100/api/sports

### 4. Run frontends

```bash
# User SPA — http://localhost:5173
cd apps/web && npm install && npm run dev

# Admin SPA — http://localhost:5174
cd apps/admin && npm install && npm run dev
```

Vite proxies `/api` and `/connect` to the gateway (`localhost:5000`).

## Build / verify

```bash
dotnet build WorldSportPartners.sln
cd apps/web && npm run build
cd apps/admin && npm run build
```

## Architecture (short)

| Layer | Tech |
|-------|------|
| User / Admin UI | Vue 3 + PrimeVue (separate SPAs) |
| Gateway | YARP |
| Auth | OpenIddict (email confirmation + captcha planned) |
| API | .NET 8, clean architecture |
| DB | PostgreSQL + EF Core |

See [docs/architecture.md](docs/architecture.md) for the approved draft summary.

## Roles

- **User** — profile, search, partner requests, messaging (accepted partners only)
- **Admin** — sports, locations, users, content moderation

## Notes

- This is a **compilable skeleton**, not the full product.
- Table Tennis is the first seeded sport (`SportSeed` / admin placeholder table).
- OpenIddict uses development certificates; replace for production.
- Captcha, email confirmation flows, messaging, and partner workflows are next steps.
