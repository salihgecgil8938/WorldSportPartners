# WorldSportPartners — Mimari özet

Kaynak: onaylı mimari taslak (2026-11-30).

## Stack

| Katman | Seçim |
|--------|--------|
| Web (kullanıcı) | Vue + PrimeVue — ayrı SPA (`apps/web`) |
| Admin | Vue + PrimeVue — ayrı SPA (`apps/admin`) |
| Backend | .NET 8, clean architecture (`services/api` + `src/*`) |
| Auth | OpenIddict (`services/identity`) — e-posta onayı + captcha (planlı) |
| Gateway | YARP (`services/gateway`) |
| DB | PostgreSQL + EF Core / LINQ |
| Repo | GitHub monorepo |
| Cloud | Azure (+ Azure DevOps CI) |

## Ürün (v1)

- İlk spor: **masa tenisi**; spor/alt kırılım DB + admin; yeni spor eklenebilir
- Profil + arama + partner isteği / kabul
- Mesajlaşma: yalnızca kabul edilmiş partnerler arasında
- Konum: dünya çapı; ülke → alt seviyeler admin’den yönetilir
- Profil (masa tenisi): seviye, kulüp, müsaitlik
- Admin: sporlar, konum, kullanıcı, içerik moderasyonu
- Üyelik ücreti: yok (ileride)

## Monorepo

```
/
  apps/web/
  apps/admin/
  services/gateway/
  services/identity/
  services/api/
  src/   # Domain / Application / Infrastructure
  docs/
```

## Güvenlik / KVKK

- Rıza, gizlilik, veri silme
- HTTPS, rate limit, captcha, e-posta doğrulama
- Roller: User / Admin
