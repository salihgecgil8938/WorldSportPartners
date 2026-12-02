# WorldSportsPartner Table Tennis

Find table tennis partners worldwide. UI: **TR + EN**.

## Stack

- `apps/web` — Vue 3 + PrimeVue (user SPA)
- `apps/admin` — Vue 3 + PrimeVue (admin SPA)
- `services/gateway` — YARP (`:5000`)
- `services/identity` — OpenIddict + ASP.NET Identity (`:5200`) — SMTP email confirm + Cloudflare Turnstile
- `services/api` — .NET 8 API (`:5100`)
- PostgreSQL + EF Core

## Prerequisites

- .NET 8 SDK, Node 20+, PostgreSQL 15+
- SMTP server (local: [Mailpit](https://github.com/axllent/mailpit) on `:1025`, UI `:8025`)
- Cloudflare Turnstile keys (or local captcha token `dev-bypass` when SecretKey empty + Development)

## Configure

Copy env examples into `appsettings.Development.json` / user-secrets / env vars:

```
ConnectionStrings__Default=Host=localhost;Port=5432;Database=worldsportpartners;Username=postgres;Password=postgres
Smtp__Host=localhost
Smtp__Port=1025
Smtp__From=noreply@worldsportpartners.local
Smtp__EnableSsl=false
Turnstile__SiteKey=...
Turnstile__SecretKey=...
Seed__AdminEmail=admin@worldsportpartners.local
Seed__AdminPassword=ChangeMe_Admin1!
```

Identity DB default: `worldsportpartners_identity`.

## Run

```bash
# Postgres DBs (once)
# CREATE DATABASE worldsportpartners;
# CREATE DATABASE worldsportpartners_identity;

# Optional local SMTP catcher
mailpit

# Backend
dotnet run --project services/api --urls http://localhost:5100
dotnet run --project services/identity --urls http://localhost:5200
dotnet run --project services/gateway --urls http://localhost:5000

# Frontends
cd apps/web && npm install && npm run dev     # http://localhost:5173
cd apps/admin && npm install && npm run dev   # http://localhost:5174
```

Default admin (if Seed configured): `admin@worldsportpartners.local` / `ChangeMe_Admin1!`

## Flows

1. Register on web (profile fields + password confirm + captcha + SMTP confirm link)
2. Confirm email → log in (captcha) — athlete profile already created at signup
3. Search partners → request → accept → REST messages
4. Admin: sports, locations (world country → city seed; Türkiye districts), users
5. Web home: live stats (athletes / countries / cities / districts)
6. Register requires country + city (default Türkiye; editable on profile)

## Build

```bash
dotnet build WorldSportPartners.sln
cd apps/web && npm run build
cd apps/admin && npm run build
```
