# RallyMate

Table tennis partner matching worldwide. UI: **TR + EN**.

Repo klasör / solution adı teknik olarak `WorldSportPartners` kalır; ürün markası **RallyMate**.

## Stack

- `apps/web` — Vue 3 + PrimeVue (kullanıcı SPA) → publish slug: `rallymate`
- `apps/admin` — Vue 3 + PrimeVue (admin SPA) → publish slug: `adm-rallymate` (`adm.` öneki; platform tire kullanır)
- `services/gateway` — YARP (`:5000`)
- `services/identity` — OpenIddict + ASP.NET Identity (`:5200`) — SMTP email confirm + Cloudflare Turnstile
- `services/api` — .NET 8 API (`:5100`)
- PostgreSQL + EF Core

Web SPA’da admin linki / nav **yok**. Admin yalnızca ayrı URL’den; `IsAdmin` / Admin rolü zorunlu.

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
Smtp__From=noreply@rallymate.local
Smtp__EnableSsl=false
Turnstile__SiteKey=...
Turnstile__SecretKey=...
Seed__AdminEmail=admin@worldsportpartners.local
Seed__AdminPassword=<set locally; do not commit>
Web__PublicBaseUrl=http://localhost:5173
```

Publish origins (örnek): `https://rallymate.apps.grok.bot`, `https://adm-rallymate.apps.grok.bot` — CORS / OpenIddict redirect URI listelerine eklenir (bkz. `.env.example`).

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

Bootstrap admin: set `Seed__AdminEmail` + `Seed__AdminPassword` via env/secrets (not committed).

## Flows

1. Register on web (profile fields + password confirm + captcha + SMTP confirm link)
2. Confirm email → log in (captcha) — athlete profile already created at signup
3. Search partners → request → accept → REST messages
4. Admin (ayrı URL): sports, locations, users — web’den erişim yok
5. Web home: live stats (athletes / countries / cities)
6. Register requires country + city (default Türkiye; editable on profile)

## Build

```bash
dotnet build WorldSportPartners.sln
cd apps/web && npm run build
cd apps/admin && npm run build
```
