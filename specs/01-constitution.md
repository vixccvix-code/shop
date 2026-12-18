# 01 — Constitution (المبادئ الثابتة)

## 1. الرؤية
متجر إلكتروني **عام** (أي نوع منتجات: إلكترونيات، أزياء، منزل، جمال، أطفال، رياضة…) بواجهة عربية RTL والعملة **الجنيه المصري**، مع لوحة أدمن تتحكم في المحتوى كله بدون ما نلمس الكود.

## 2. القرارات التقنية (غير قابلة للتفاوض)

| الطبقة | القرار |
|--------|--------|
| Backend | ASP.NET Core Web API (.NET LTS الأحدث)، C#، Clean Architecture |
| ORM | EF Core + Npgsql، Migrations فقط (ممنوع تعديل DB يدويًا) |
| Database | PostgreSQL |
| Auth | JWT (access 15 دقيقة) + Refresh Token (httpOnly cookie)، ASP.NET Identity بمفاتيح **`Guid` صريحة** (`IdentityUser<Guid>` / `IdentityRole<Guid>`) وكل `user_id` في الجداول = `uuid` |
| API Versioning | `/api/v1` في كل المسارات (Asp.Versioning، الإصدار في الـ URL) |
| Validation | FluentValidation |
| Mapping | Mapster أو mapping يدوي (بدون منطق في الـ Controllers) |
| Logging | Serilog |
| Docs | Swagger/OpenAPI — هو مصدر الحقيقة لعقد الـ API |
| Frontend | Next.js + TypeScript + Tailwind + shadcn/ui + TanStack Query + React Hook Form + Zod |
| Frontend API client | يتولّد تلقائيًا من OpenAPI (orval أو openapi-typescript) |
| Storage للصور | S3-compatible (MinIO محليًا) أو wwwroot/uploads في أول مرحلة، خلف interface `IFileStorage` |
| Container | Docker + docker-compose (db, api, storefront, admin) |
| هوية المتجر | وقت التشغيل من الأدمن: الاسم (ع/E)، اللوجو، الفافيكون، **لون أساسي واحد**، الخط العربي (3 خطوط مقفولة) — BR-8. والباقي توكنز وقت البناء |

## 3. النطاق

**داخل النطاق:** كتالوج، أقسام، براندات، بانرز، سلة، طلبات (دفع عند الاستلام)، مفضلة، حسابات عملاء، عناوين، كوبونات، مخزون واحد، لوحة أدمن، تقارير أساسية.

**خارج النطاق (v1):** بوابة دفع أونلاين، تعدد الفروع/المخازن، تطبيق موبايل، برنامج ولاء/نقاط، تعدد العملات، مقارنة منتجات، مراجعات العملاء (تتأجل لـ v2).

## 4. قواعد الكود

1. **Clean Architecture:** `Domain` ← `Application` ← `Infrastructure` ← `Api`. الـ Domain لا يعتمد على أي حاجة.
2. الـ Controllers رفيعة: تستدعي Handler/Service فقط (يُفضّل MediatR أو Services صريحة — يُختار واحد ويُلتزم به).
3. كل endpoint للأدمن تحت `/api/v1/admin/*` وعليه `[Authorize(Roles="Admin,Staff")]` + Policy بالصلاحية. والعام تحت `/api/v1/*`.
4. الأسعار `numeric(12,2)` والعملة **جنيه مصري (EGP)** ثابتة في كود الـ Domain (`Currency.Egp`) — مش إعداد من الأدمن. التفاصيل في §6 (BR-1).
5. **Soft delete** (`IsDeleted`) للمنتجات والأقسام والبانرز؛ الطلبات لا تُحذف أبدًا.
6. **المفاتيح والتواقيت** — تلات بنود، والسكيما في `07` ملتزمة بيهم حرفيًا:
   1. كل جدول له مفتاح أساسي. الكيانات = `id uuid` بـ `gen_random_uuid()`. الاستثناء الوحيد: السجل الـ append-only عالي الحجم (`audit_logs`) يجوز له `bigserial`.
   2. كل **جدول كيان** (بيتعمل/بيتعدّل من الأدمن أو الـ API وليه هوية مستقلة) فيه `created_at` و `updated_at` من نوع `timestamptz`.
   3. **جداول الربط** (`product_categories`, `product_tags`, `user_roles`, `role_permissions`) و**المجموعات التابعة** (`product_images`, `order_items`) و**السجلات append-only** (`order_status_history`, `stock_movements`, `audit_logs`, `refresh_tokens`) مستثناة من `updated_at`، وبتاخد `created_at` بس لما وقت الإنشاء نفسه معلومة (`order_status_history`, `stock_movements`, `wishlists`, `refresh_tokens`, `audit_logs`). تصنيف كل جدول مكتوب في رأس `07`.
7. **التعريب/الإنجليزي:** أي عمود نص قابل للترجمة وبيظهر للعميل ليه توأم `*_en` (nullable) جنب `*_ar` الإجباري — بدون استثناء لجدول محتوى. العربي هو المصدر، ولو الإنجليزي فاضي يرجع العربي وقت القراءة (`Accept-Language`). واجهة v1 عربية بس، والسكيما جاهزة للإنجليزي من أول يوم.
8. تعديل المخزون يتم داخل Transaction + `xmin`/RowVersion للحماية من التعارض (لا overselling).
9. لا أسرار في الريبو — `appsettings` + env vars.
10. كل PR يحتوي اختبارات: Unit للـ Domain/Application، Integration للـ API (Testcontainers + Postgres).

## 5. قواعد الواجهة
- **ممنوع** أي لون/مسافة/خط/ظل مكتوب Hardcoded في الـ components. كله من Design Tokens (`03-design-system.md`). الاستثناء الوحيد في النظام كله: `store_identity.brand_color` — مدخل واحد من الأدمن بيعدّي بوابة تباين وبيولّد سلسلة brand-* (BR-8). أي لون تاني من الأدمن (بانرات مثلًا) يبقى **مرجع توكن** مش قيمة hex.
- RTL أولًا: استخدم Logical Properties (`ms-`, `me-`, `ps-`, `pe-`, `start`, `end`) ولا تستخدم `left/right`.
- Responsive: mobile-first. نقاط الكسر: 360 / 768 / 1024 / 1280 / 1536.
- Accessibility: تباين WCAG AA، focus واضح، `aria-label` بالعربي.
- الأداء: صور WebP/AVIF، lazy-loading، SSR/ISR لصفحات المتجر (SEO مهم).

## 6. قواعد العمل الموحّدة (Single Source of Truth)

> أي ملف تاني بيشير لهنا ومش بيكرر القاعدة بصيغة مختلفة. لو في تعارض، **الملف ده هو الصح**.

| # | القاعدة |
|---|---------|
| **BR-1 العملة** | الجنيه المصري `EGP` (رمز العرض «ج.م») في كل مكان. تُسجَّل في عمود `orders.currency` **وقت إنشاء الطلب** (وتتنسخ لـ `order_items` عبر الطلب)، فلو اتغيّرت العملة مستقبلًا الطلبات القديمة تتفسّر صح. العرض في الواجهات من `order.currency` للطلبات ومن الثابت `EGP` للكتالوج، عبر دالة `formatMoney()` واحدة. |
| **BR-2 المخزون** | يُخصم **وقت إنشاء الطلب** (حالة `new`) داخل نفس الـ Transaction بـ `UPDATE … SET stock_qty = stock_qty - @q WHERE stock_qty >= @q`. يرجع **كله** عند الإلغاء (`cancelled`). حالة `returned` (بعد التسليم) **لا ترجّع تلقائيًا**؛ الأدمن يعمل تعديل يدوي بسبب `return`. كل حركة تتسجل في `stock_movements`. تأكيد الطلب/تجهيزه **لا يغيّر** المخزون. |
| **BR-3 حد الشحن المجاني** | قيمة واحدة فقط: `store_settings.free_shipping_threshold` (فارغة = مفيش شحن مجاني). `shipping_zones` فيها رسوم ومدة فقط، **مفيش حد مجاني لكل منطقة**. الـ API هو اللي يطبّقها في `/shipping/quote` و `POST /orders`، والواجهة تقرأها من `/settings/public` للعرض فقط. |
| **BR-4 sales_count** | يزيد (بكمية كل صنف) **مرة واحدة عند أول انتقال إلى `delivered`**، في نفس Transaction تغيير الحالة. ينقص بنفس الكمية لو الطلب اتحوّل بعد كده لـ `returned`. الطلب الجديد/الملغي **لا يلمسه**. «الأكثر مبيعًا» يعتمد عليه. |
| **BR-5 الـ API** | كل المسارات تحت `/api/v1` (عام) و`/api/v1/admin` (أدمن). أي إشارة لمسار من غير `/api/v1` تعتبر اختصار للقراءة فقط. |
| **BR-6 البحث العربي** | نفس خوارزمية التطبيع في مكانين: دالة SQL `normalize_ar()` وكلاس C# `ArabicNormalizer`: حذف التشكيل والتطويل، `أ/إ/آ/ٱ → ا`، **`ة → ه`**، **`ى → ي`**، الأرقام الهندية → لاتينية، lowercase. تُطبَّق على `search_text` عند الحفظ وعلى `q` عند البحث. نفس test vectors للاتنين. |
| **BR-7 الهوية** | مفاتيح Identity كلها `uuid`/`Guid` وجداولها snake_case (`users`, `roles`, `user_roles`). |
| **BR-8 هوية المتجر** | اسم المتجر (ع/E)، اللوجو، الفافيكون، **لون أساسي واحد**، والخط العربي (من 3 خطوط مقفولة) تُدار من الأدمن وقت التشغيل في جدول `store_identity`. اللون بيدخل بوابة تباين WCAG AA (R1…R5) ويتفشل بـ `422 identity.contrast_failed` + لون مقترح، وسلسلة brand-50…900 تُشتق منه في السيرفر بمزج ثابت، وتُحقن CSS variables من الـ SSR بدون وميض. الباقي (مسافات، radii، مقياس الخط، ظلال، حركة، breakpoints، accent، السلالم المحايدة) وقت البناء. التفاصيل في `11-store-identity.md`. |
| **BR-9 الضريبة (مؤجلة)** | الضريبة **خارج نطاق v1 بقرار صريح**. الأسعار نهائية وشاملة أي ضريبة، ومفيش سطر ضريبة ولا عمود `tax_*` في `orders`، ولا حساب ضريبة في `POST /orders` ولا في الفاتورة. لو دخلت بعدين: `orders.tax_total` + snapshot لنسبة الضريبة + تعديل الفاتورة + قرار «الأسعار شاملة ولا لا» — وده تغيير سكيما مش إعداد. |

## 7. تعريف "تم" (Definition of Done)
- Endpoint موثّق في Swagger وله اختبار.
- الشاشة مطابقة للـ Design System ومجربة على موبايل + ديسكتوب + RTL.
- لا warnings في build/lint.
- Migration مُضافة ومجرّبة على DB فاضية.
- أي component جديد متحقق على **السلسلة المشتقة** من لون الهوية (فاتح + غامق)، مش على اللون الافتراضي بس.
