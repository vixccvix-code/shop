# 06 — Architecture

## 1. هيكل الريبو (Monorepo)

```
shop/
├── specs/                         # ملفات الـ spec kit دي
├── frontend/                      # ← الفرونت
│   ├── apps/
│   │   ├── storefront/            # Next.js — المتجر (SSR/ISR، SEO)
│   │   └── admin/                 # Next.js (أو Vite SPA) — لوحة الأدمن
│   ├── packages/
│   │   ├── ui/                    # Design System (tokens + components) — 03
│   │   ├── api-client/            # مولّد من OpenAPI (types + hooks)
│   │   ├── i18n/                  # ar.json / en.json
│   │   └── config/                # eslint, tsconfig, tailwind preset
│   ├── package.json               # pnpm workspaces + turborepo
│   └── turbo.json
├── backend/                       # ← الباك (ASP.NET Core)
│   ├── src/
│   │   ├── Shop.Domain/           # Entities, ValueObjects, Enums, Domain Events
│   │   ├── Shop.Application/      # UseCases (Commands/Queries), DTOs, Validators, Interfaces
│   │   ├── Shop.Infrastructure/   # EF Core (Npgsql), Migrations, Identity, FileStorage, Email
│   │   └── Shop.Api/              # Controllers, Middleware, Auth, Swagger, Program.cs
│   ├── tests/
│   │   ├── Shop.Domain.Tests/
│   │   ├── Shop.Application.Tests/
│   │   └── Shop.Api.IntegrationTests/   # Testcontainers.PostgreSql
│   └── Shop.sln
├── database/                      # ← الداتا بيز
│   ├── schema.sql                 # نسخة مرجعية (07)
│   ├── seed/                      # بيانات تجريبية (أقسام، براندات، منتجات، بانرز)
│   └── scripts/                   # backup/restore
├── docker-compose.yml             # postgres, minio, api, storefront, admin
└── .github/workflows/             # CI: build + test + lint + docker
```

## 2. مخطط التواصل

```
 Browser ──► storefront (Next.js, SSR) ──┐
 Browser ──► admin (Next.js/SPA)    ─────┼──► ASP.NET Core API ──► PostgreSQL
                                         │          │
                                         │          └──► File Storage (MinIO/S3 | wwwroot)
                                         └── /api/*  (public)  /api/admin/* (JWT + roles)
```

- الـ API واحد، فيه مجموعتين: `public` و `admin`.
- الـ storefront يجلب بيانات الصفحات على السيرفر (SSR/ISR مع `revalidate` + tag-based revalidation يُستدعى من الـ API عند نشر تغييرات: `POST /revalidate`).
- CORS مقفول على دومينات المتجر والأدمن فقط.

## 3. Backend — الطبقات

| الطبقة | المسؤولية | يعتمد على |
|--------|-----------|-----------|
| Domain | Entities + قواعد العمل (Order.Confirm(), Product.AdjustStock()) | لا شيء |
| Application | Use cases (CQRS مع MediatR)، Validators، Interfaces (`IAppDbContext`, `IFileStorage`, `ICurrentUser`) | Domain |
| Infrastructure | تنفيذ الـ interfaces، EF Core، Identity، التخزين | Application |
| Api | HTTP فقط: Controllers, Filters, ProblemDetails, Auth | Application + Infrastructure (DI) |

**نقاط مهمة:**
- **Pipeline Behaviors:** Validation → Logging → Transaction.
- **Errors:** RFC 7807 `ProblemDetails` موحّد؛ أكواد أخطاء ثابتة (`stock.insufficient`, `coupon.expired`).
- **Caching:** `IMemoryCache`/Redis (اختياري) لـ: شجرة الأقسام، الصفحة الرئيسية، الإعدادات — مع invalidation عند الكتابة.
- **Background jobs:** Hosted Services أو Hangfire (v1: تفعيل/إخفاء البانرز المجدولة، تنبيهات المخزون).
- **Search:** Postgres FTS + `pg_trgm` + `unaccent` (عمود `search_text` مُطبّع للعربي).
- **Concurrency:** `xmin` كـ concurrency token على `products`؛ خصم المخزون بـ `UPDATE ... SET stock = stock - @q WHERE id=@id AND stock >= @q` داخل Transaction.
- **Order numbers:** Sequence في Postgres (`order_number_seq`) بصيغة `ORD-2026-000123`.
- **Images:** عند الرفع تُولَّد نسخ (thumb 200 / md 600 / lg 1200) بصيغة WebP (ImageSharp).

## 4. الأمان
- Passwords: ASP.NET Identity (PBKDF2/Argon2 حسب الإعداد).
- JWT قصير العمر + Refresh rotation + إبطال عند تسجيل الخروج.
- Authorization بـ Policies من الصلاحيات (`products.write` …).
- Rate limiting (`AddRateLimiter`) على `/auth/*` و `/orders`.
- رفع الملفات: تحقق من النوع والحجم (≤ 5MB) وإعادة ترميز الصور.
- OWASP: Input validation، Output encoding، Security headers، HTTPS only.

## 5. البيئات والـ DevOps
- `Development` (docker-compose)، `Staging`، `Production`.
- CI: `dotnet build/test` + `pnpm lint/typecheck/test/build` + بناء Docker images.
- Health checks: `/health` (DB + storage).
- Observability: Serilog → Seq/Console، OpenTelemetry اختياري.
- Migrations تُطبّق عند الـ deploy بخطوة منفصلة (ليس عند startup في Production).
