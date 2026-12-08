# Table Tennis Community

Table tennis partner matching worldwide. UI: **TR + EN**.

Repo klasör / solution adı teknik olarak `WorldSportPartners` kalır; ürün markası **Table Tennis Community**.

## Stack

- `apps/web` — Vue 3 + PrimeVue (kullanıcı SPA) → publish slug: `table-tennis-community`
- `apps/admin` — Vue 3 + PrimeVue (admin SPA) → publish slug: `adm-table-tennis-community` (`adm-` öneki)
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
Smtp__From=noreply@tabletenniscommunity.local
Smtp__EnableSsl=false
Turnstile__SiteKey=...
Turnstile__SecretKey=...
Seed__AdminEmail=admin@worldsportpartners.local
Seed__AdminPassword=<set locally; do not commit>
Web__PublicBaseUrl=http://localhost:5173
```

Publish origins (örnek): `https://world-sport-partners.apps.grok.bot`, `https://adm-rallymate.apps.grok.bot` (ve hedef slug’lar `table-tennis-community` / `adm-table-tennis-community`) — CORS / OpenIddict listelerine eklenir (bkz. `.env.example`).

**Login notu:** Grok Build yalnızca Vue SPA yayınlar. Canlı login için hosted API/Identity URL’lerini `VITE_API_BASE` / `VITE_IDENTITY_BASE` veya `public/runtime-config.json` ile vermen gerekir. Yerelde Vite, API `:5100` ve Identity `:5200`’e proxy eder (gateway `:5000` opsiyonel).

Identity DB default: `worldsportpartners_identity`. Dev admin (Development): `admin@worldsportpartners.local` / `LocalAdmin1!`.

## Run

```bash
# Postgres DBs (once)
# CREATE DATABASE worldsportpartners;
# CREATE DATABASE worldsportpartners_identity;

docker compose up -d   # postgres + mailpit (if available)
dotnet run --project services/api
dotnet run --project services/identity
dotnet run --project services/gateway
cd apps/web && npm i && npm run dev
cd apps/admin && npm i && npm run dev
```

## Notes

- Spor filtresi UI’da gizli; partner / antrenör arama varsayılanı masa tenisi.
- Antrenör / sporcu rolleri: kayıt + profil; ücret opsiyonel.
