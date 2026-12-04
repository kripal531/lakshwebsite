# Laksh Suthar — Luxury Construction Website

Business website and admin CMS for **Laksh Suthar, Contractor & Builder — Dungarpur, Rajasthan**.

| Layer | Technology |
|---|---|
| Frontend | React 19 + Vite, React Router, React Hook Form + Zod, Axios |
| Backend | ASP.NET Core Web API (.NET 10 LTS), Clean Architecture + Repository Pattern |
| Data | EF Core 10 + Npgsql → PostgreSQL database **`Laksh`** (manage with pgAdmin 4) |
| Auth | JWT bearer tokens, ASP.NET Core Identity password hasher (PBKDF2), lockout, token revocation |

```
lakshwebsite/
├─ backend/
│  ├─ Laksh.Domain/          Entities, enums, base audit types
│  ├─ Laksh.Application/     DTOs, validators (FluentValidation), mapping, use-case services, repository interfaces
│  ├─ Laksh.Infrastructure/  EF Core DbContext, migrations, repositories, image storage (SkiaSharp), JWT, seeding
│  └─ Laksh.WebApi/          Controllers, middleware, auth, rate limiting, Swagger
├─ laksh-client/             React + Vite frontend (public site + /admin)
└─ database/laksh_schema.sql Idempotent SQL script generated from the EF migrations (for review in pgAdmin)
```

---

## 1. Run locally

**Prerequisites:** .NET SDK 10, Node 20+, PostgreSQL (with pgAdmin 4).

### Database
The `Laksh` database is created/updated automatically on API start-up via EF Core migrations
(`Database:MigrateOnStartup`). Copy `backend/Laksh.WebApi/appsettings.Development.example.json` to `appsettings.Development.json`
(this file is git-ignored) and fill in your PostgreSQL password, a JWT key and the first admin login:

```
Host=localhost;Port=5432;Database=Laksh;Username=postgres;Password=YOUR_PASSWORD
```

To apply the schema manually instead, open `database/laksh_schema.sql` in pgAdmin's Query Tool and run it,
or run `dotnet ef database update -p Laksh.Infrastructure -s Laksh.WebApi` from `backend/`.

### API
```bash
cd backend
dotnet run --project Laksh.WebApi
```
- API: http://localhost:5230 · Swagger: http://localhost:5230/swagger

### Frontend
```bash
cd laksh-client
npm install
npm run dev
```
- Website: http://localhost:5173 (Vite proxies `/api`, `/uploads`, `/sitemap.xml` to the API)
- Admin: http://localhost:5173/admin

### First admin login
The first admin is created from `Seed:AdminEmail` / `Seed:AdminPassword` when no admin exists yet.
Change the password straight away under **Admin → My account**.

---

## 2. What's included

**Public site:** Home (hero, intro, services, featured projects, commitments, construction journey,
approved testimonials, service areas, CTA) · About · Services + service detail (overview, scope, process,
suitable for, FAQs, enquiry CTA) · Projects with category filters + project detail with lightbox gallery ·
Gallery (categories, captions, lightbox) · FAQs (grouped, FAQPage structured data) · Contact / Request an
estimate · Privacy · 404. Mobile sticky Call / WhatsApp / Enquire bar.

**Admin (`/admin`):** dashboard stats and activity · enquiries (search, filter by status/type/date, status
workflow New → Contacted → Site Visit → Estimate Sent → Won/Lost, internal notes, CSV export, archive) ·
projects (create/edit, status, publish, feature, multi-photo upload, alt text/captions, reorder, cover,
SEO fields, soft delete) · project & gallery categories · services (CRUD, reorder, publish, image, SEO) ·
gallery · testimonials (cannot publish without consent) · FAQs · website settings · admin users (Admin /
Editor roles) · change password.

**Honesty safeguards from the brief**
- No fabricated testimonials, completed projects, phone numbers, awards or certifications.
- Phone, WhatsApp and email are only shown publicly after **"contact details verified"** is ticked in
  Settings; address and map only after **"address confirmed"**. The API enforces this too.
- The 3 seeded projects are flagged **Sample content** (badge + notice, `noindex`) and have status *Ongoing*.
  Delete them before launch. Production seeding (`Seed:SampleProjects`) is off by default.
- FAQ answers that depend on business policy are seeded as hidden drafts marked "[Owner to confirm]".
- "Structural & Civil Works" and "Finishing, Flooring & Waterproofing" are seeded **unpublished** until confirmed.
- Images are clearly labelled placeholders until real photographs are uploaded.

**Security:** JWT with server-side revocation (security stamp changes on logout / password change /
deactivation) · 5-attempt lockout · login and enquiry rate limits · honeypot + minimum fill time on the
enquiry form · FluentValidation on every write · role-based policies · upload checks (extension, size,
file signature, full decode, re-encode to WebP, random file names — strips EXIF/GPS) · security headers +
HSTS in production · CSV formula-injection protection · central exception handler with a consistent
`{ success, data, message, errors }` response.

**SEO & performance:** per-page titles/descriptions, canonical URLs, Open Graph, JSON-LD
(GeneralContractor, FAQPage), `/sitemap.xml` (generated from published content), `robots.txt`,
WebP images + thumbnails, lazy loading, code-split routes (admin code is never loaded by visitors),
self-hosted fonts, `prefers-reduced-motion` support.

---

## 3. Configuration

All settings live in `appsettings.json` and can be overridden with environment variables
(`__` = section separator). **Never commit production secrets.**

| Key | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection |
| `Jwt__Key` | Signing key — 32+ random characters (required) |
| `Jwt__ExpiryMinutes` | Admin session length (default 480) |
| `Cors__AllowedOrigins__0` | Frontend origin if hosted on a different domain |
| `App__PublicSiteUrl` | Public site URL used in the sitemap |
| `Storage__RootPath` / `Storage__PublicBasePath` | Where uploads are stored / served |
| `Seed__AdminEmail`, `Seed__AdminPassword` | First admin (only used while no admin exists) |
| `Seed__SampleProjects` | `false` in production |
| `Swagger__Enabled` | Expose Swagger outside Development |

Frontend: copy `laksh-client/.env.example` to `.env` and set `VITE_API_BASE_URL` / `VITE_SITE_URL` as needed.

---

## 4. Deploy free on Render (one click)

The repo includes a `Dockerfile` (builds React + the API into one container) and a `render.yaml` Blueprint
(free web service + free PostgreSQL, Singapore region).

1. Open **https://render.com/deploy?repo=https://github.com/kripal531/lakshwebsite** and sign in to Render
   (GitHub login is easiest).
2. Enter `Seed__AdminEmail` and `Seed__AdminPassword` for the first admin account
   (min. 10 characters, with upper-case, lower-case and a number), then click **Apply**.
3. Wait for the first build (~5–10 min). The site is served at `https://laksh-suthar.onrender.com`
   (or the URL Render shows). The admin panel is at `/admin`.

Every push to `main` redeploys automatically. Database tables are created automatically on start-up.

**Free-tier limits to know about**
- The web service **sleeps after 15 minutes without visitors**; the next visit takes ~50 seconds to wake it.
- The free PostgreSQL database **expires 30 days after creation** unless upgraded (Render emails before deletion).
- The free service has **no persistent disk**: images uploaded in the admin panel are lost on every redeploy or
  restart. For real use, upgrade to a paid instance with a persistent disk (mount it and set
  `Storage__RootPath` to the mount path), or move images to cloud storage.

## 5. Deploy elsewhere (outline)

1. **Database:** create `Laksh` on the production server; set the connection string as an environment variable.
2. **API:** `dotnet publish backend/Laksh.WebApi -c Release -o out`, host behind IIS or Nginx with HTTPS, and set
   `ASPNETCORE_ENVIRONMENT=Production`, `Jwt__Key`, `ConnectionStrings__DefaultConnection`, `Seed__AdminEmail`,
   `Seed__AdminPassword`, `App__PublicSiteUrl`. Make sure `Storage__RootPath` is writable and persistent.
3. **Frontend:** `npm run build` in `laksh-client`, serve `dist/` as static files with an SPA fallback to
   `index.html`. Route `/api`, `/uploads` and `/sitemap.xml` to the API (or set `VITE_API_BASE_URL` + CORS).
4. Update `laksh-client/public/robots.txt` with the absolute sitemap URL.
5. Sign in, change the admin password, fill in **Settings**, delete the sample projects, and upload real photographs.

### Backups
```bash
pg_dump -h localhost -U postgres -F c -f laksh_YYYYMMDD.dump Laksh          # database
# plus a copy of backend/Laksh.WebApi/wwwroot/uploads (or your Storage__RootPath)
pg_restore -h localhost -U postgres -d Laksh --clean laksh_YYYYMMDD.dump    # restore
```
In pgAdmin: right-click the `Laksh` database → **Backup…** / **Restore…**.

### Schema changes
```bash
cd backend
dotnet ef migrations add <Name> -p Laksh.Infrastructure -s Laksh.WebApi -o Persistence/Migrations
dotnet ef migrations script --idempotent -p Laksh.Infrastructure -s Laksh.WebApi -o ../database/laksh_schema.sql
```

---

## 6. Before launch: information needed from Laksh
- Official business name and logo
- Verified phone, WhatsApp, email and business address
- Exact services offered (publish or remove the two draft services)
- Confirmed service areas around Dungarpur
- Real project photographs (with permission), descriptions and status
- Approved testimonials with consent
- Business hours, estimate / site-visit process, payment milestones, handover process (for the FAQs)
- Reviewed privacy notice and any registration or licence details to display
