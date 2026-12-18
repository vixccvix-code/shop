# 01 — Constitution (المبادئ الثابتة)

## 1. الرؤية
متجر إلكتروني لمنتجات الصيدلية والعناية والجمال (على نمط nahdionline) بواجهة عربية RTL، مع لوحة أدمن تتحكم في المحتوى كله بدون ما نلمس الكود.

## 2. القرارات التقنية (غير قابلة للتفاوض)

| الطبقة | القرار |
|--------|--------|
| Backend | ASP.NET Core Web API (.NET LTS الأحدث)، C#، Clean Architecture |
| ORM | EF Core + Npgsql، Migrations فقط (ممنوع تعديل DB يدويًا) |
| Database | PostgreSQL |
| Auth | JWT (access 15 دقيقة) + Refresh Token (httpOnly cookie)، ASP.NET Identity |
| Validation | FluentValidation |
| Mapping | Mapster أو mapping يدوي (بدون منطق في الـ Controllers) |
| Logging | Serilog |
| Docs | Swagger/OpenAPI — هو مصدر الحقيقة لعقد الـ API |
| Frontend | Next.js + TypeScript + Tailwind + shadcn/ui + TanStack Query + React Hook Form + Zod |
| Frontend API client | يتولّد تلقائيًا من OpenAPI (orval أو openapi-typescript) |
| Storage للصور | S3-compatible (MinIO محليًا) أو wwwroot/uploads في أول مرحلة، خلف interface `IFileStorage` |
| Container | Docker + docker-compose (db, api, storefront, admin) |

## 3. النطاق

**داخل النطاق:** كتالوج، أقسام، براندات، بانرز، سلة، طلبات (دفع عند الاستلام)، مفضلة، حسابات عملاء، عناوين، كوبونات، مخزون واحد، لوحة أدمن، تقارير أساسية.

**خارج النطاق (v1):** بوابة دفع أونلاين، تعدد الفروع/المخازن، تطبيق موبايل، برنامج ولاء/نقاط، روشتات وربط مع نظام صيدلاني، مقارنة منتجات، مراجعات العملاء (تتأجل لـ v2).

## 4. قواعد الكود

1. **Clean Architecture:** `Domain` ← `Application` ← `Infrastructure` ← `Api`. الـ Domain لا يعتمد على أي حاجة.
2. الـ Controllers رفيعة: تستدعي Handler/Service فقط (يُفضّل MediatR أو Services صريحة — يُختار واحد ويُلتزم به).
3. كل endpoint للأدمن تحت `/api/admin/*` وعليه `[Authorize(Roles="Admin,Staff")]` + Policy بالصلاحية.
4. الأسعار `numeric(12,2)` والعملة في إعدادات المتجر (Default: SAR أو EGP — تتغير من الأدمن).
5. **Soft delete** (`IsDeleted`) للمنتجات والأقسام والبانرز؛ الطلبات لا تُحذف أبدًا.
6. كل جدول فيه `Id (uuid)`, `CreatedAt`, `UpdatedAt`.
7. نصوص قابلة للترجمة تتخزن في أعمدة `*_ar` و `*_en` (مثل `name_ar`, `name_en`).
8. تعديل المخزون يتم داخل Transaction + `xmin`/RowVersion للحماية من التعارض (لا overselling).
9. لا أسرار في الريبو — `appsettings` + env vars.
10. كل PR يحتوي اختبارات: Unit للـ Domain/Application، Integration للـ API (Testcontainers + Postgres).

## 5. قواعد الواجهة
- **ممنوع** أي لون/مسافة/خط/ظل مكتوب Hardcoded في الـ components. كله من Design Tokens (`03-design-system.md`).
- RTL أولًا: استخدم Logical Properties (`ms-`, `me-`, `ps-`, `pe-`, `start`, `end`) ولا تستخدم `left/right`.
- Responsive: mobile-first. نقاط الكسر: 360 / 768 / 1024 / 1280 / 1536.
- Accessibility: تباين WCAG AA، focus واضح، `aria-label` بالعربي.
- الأداء: صور WebP/AVIF، lazy-loading، SSR/ISR لصفحات المتجر (SEO مهم).

## 6. تعريف "تم" (Definition of Done)
- Endpoint موثّق في Swagger وله اختبار.
- الشاشة مطابقة للـ Design System ومجربة على موبايل + ديسكتوب + RTL.
- لا warnings في build/lint.
- Migration مُضافة ومجرّبة على DB فاضية.
