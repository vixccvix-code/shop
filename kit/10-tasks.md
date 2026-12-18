# 10 — Tasks

الصيغة: `[ID] (أولوية P0/P1/P2) — المهمة — معيار القبول`. نفّذ بالترتيب؛ كل Phase يقفل قبل اللي بعده.

## Phase 0 — Foundation
- [ ] **T001 P0** إنشاء monorepo (`frontend/`, `backend/`, `database/`, `specs/`) + pnpm/turbo + `.editorconfig` + **نقل ملفات `kit/` زي ما هي لـ `specs/` وحذف `kit/`** — يبني من الصفر بأمر واحد، والكيت في مكانه النهائي.
- [ ] **T002 P0** `docker-compose.yml` (postgres:17, minio, pgadmin اختياري) — `docker compose up` يشغّل DB.
- [ ] **T003 P0** Solution ASP.NET: Domain/Application/Infrastructure/Api + Swagger + Serilog + Health + ProblemDetails — `/swagger` و `/health` شغالين.
- [ ] **T004 P0** EF Core + Npgsql + `UseSnakeCaseNamingConvention()` + Identity بمفاتيح `Guid` (`IdentityUser<Guid>`/`IdentityRole<Guid>` → جداول `users`/`roles`/`user_roles` حسب `07`) + أول Migration + Seed (Admin + Roles + Permissions) — كل `user_id` في السكيما `uuid` بـ FK.
- [ ] **T004b P0** إعداد Asp.Versioning: كل الـ Controllers تحت `/api/v1` و`/api/v1/admin`، و Swagger يعرض v1 — لا يوجد route بدون `/api/v1`.
- [ ] **T005 P0** Auth: login/refresh/logout + Policies بالصلاحيات — اختبار تكامل لدخول أدمن.
- [ ] **T006 P0** `packages/ui`: tokens.css + tailwind preset من `03-design-system.md` + ESLint rule لمنع hex + `formatMoney()` (EGP افتراضي، يقبل `currency`) مع اختبارات. — التوكنز بتتبني على **الافتراضيات**، ولون الهوية بييجي فوقها وقت التشغيل (BR-8 / T113–T116).
- [ ] **T007 P0** Primitives: Button, Input, Select, Checkbox, Switch, Badge, Card, Dialog, Drawer, Tabs, Toast, Skeleton — كلها في Storybook بحالاتها + RTL.
- [ ] **T008 P0** توليد `api-client` من OpenAPI + سكربت `pnpm gen:api`.
- [ ] **T009 P1** CI (build/test/lint) + Docker images.
- [ ] **T010 P0** **Setup تطبيق الأدمن** `frontend/apps/admin` (يسبق T105): Next.js App Router + TypeScript منفصل عن المتجر، port 3001، `robots: noindex`؛ يستورد `packages/ui` و`api-client` و`i18n` و`config`؛ `<html dir="rtl" lang="ar">` + الخط + tokens؛ صفحة `/login` تستدعي `/api/v1/auth/login`، التوكن/الـ refresh في httpOnly cookie؛ `middleware.ts` يحمي كل المسارات ما عدا `/login` ويحوّل للدخول عند انتهاء الجلسة؛ Layout فاضي بـ placeholder للـ AdminShell؛ `NEXT_PUBLIC_API_URL` من env؛ Dockerfile + خدمة `admin` في `docker-compose.yml`؛ إضافة التطبيق لـ `turbo.json` وسكربتات `pnpm dev/build/lint --filter admin`. — معيار القبول: `pnpm --filter admin dev` يفتح صفحة الدخول، دخول أدمن Seed ينجح ويظهر Layout فاضي، ودخول عميل عادي مرفوض (403).

## Phase 1 — Catalog & Admin core
- [ ] **T101 P0** Entities+Migrations: brands, categories, products, product_categories, product_images, tags, stock_movements (من `07`).
- [ ] **T102 P0** Application: Commands/Queries + Validators للمنتجات (حساب `sale_price`، التحقق من الخصم).
- [ ] **T103 P0** `IFileStorage` + رفع الصور + توليد thumb/md/lg WebP.
- [ ] **T104 P0** Controllers الأدمن: products/categories/brands/tags/inventory (حسب `08`).
- [ ] **T105 P0** `AdminShell` داخل `apps/admin` (Sidebar RTL قابل للطي + Topbar + Breadcrumb + ⌘K) — يعتمد على T010.
- [ ] **T106 P0** `DataTable` عام (فرز/فلاتر/اختيار/Pagination/Skeleton/Empty).
- [ ] **T107 P0** شاشة قائمة المنتجات + Bulk actions + Inline stock/price.
- [ ] **T108 P0** نموذج المنتج (كل البطاقات + ImageUploader بالسحب + sticky save + محرر **المواصفات** مفتاح/قيمة بالسحب).
- [ ] **T109 P1** شجرة الأقسام (drag & drop) + البراندات + الوسوم.
- [ ] **T110 P1** شاشة المخزون + Drawer سجل الحركة.
- [ ] **T111 P1** استيراد/تصدير Excel + قالب.
- [ ] **T112 P1** Audit Log middleware.
- [ ] **T113 P0** `store_font` + `store_identity` (سطر واحد، قيود في الـ DB) + Migration + seed بالسطر الافتراضي (قيم `03`) + تحويل `banners.bg_color/badge_color` لتوكنز `bg_token`/`badge_token` + `title_en/subtitle_en/button_text_en/badge_text_en` + `products.short_desc_en` (قاعدة 7) — Migration تعمل على DB فاضية والـ seed يطلّع متجر شغال بالافتراضيات.
- [ ] **T114 P0** `BrandPalette.Derive(hex)` (مزج ثابت 11 §4.1) + `ContrastChecker` (WCAG، R1…R5) + مولّد اللون المقترح (HSL خطوة 1%) في `Shop.Application` + Unit tests بفيكتورز ثابتة: `#1F57BE` يعدّي كل القواعد؛ `#FFEB3B` يفشل R1/R2 ويطلع اقتراح بيعدّي؛ `#808080` النتيجة ثابتة ومطابقة للـ snapshot.
- [ ] **T115 P0** `GET /settings/public` بالـ `identity` + `brandScale` (اشتقاق سيرفر فقط) + كاش `settings:public` + revalidate عند الحفظ + `PUT /admin/settings/identity` + `POST .../preview` + رفع لوجو/فافيكون (وتعقيم SVG) — اختبارات: `422 identity.contrast_failed` بالكود والاقتراح، preview = Derive، الحفظ يبطّل الكاش ويستدعي revalidate، و`audit_logs` فيه صف.
- [ ] **T116 P0** حقن الثيم من السيرفر في `apps/storefront` و`apps/admin` (style في `<head>` + كلاس الخط + preload + فافيكون) + fallback للافتراضيات لو الإعدادات فشلت — Playwright: كونтекست جديد بعد تغيير اللون أول رسم باللون الجديد، `<style id="store-theme">` موجود في HTML السيرفر، CLS < 0.1، ومفيش طلب ثيم من العميل.
- [ ] **T117 P1** شاشة «الإعدادات ← الهوية» في الأدمن: الحقول + معاينة حية + عداد تباين R1…R5 + زر «استخدم اللون المقترح» + رفع لوجو/فافيكون + آخر تحديث/مين عدّل — الشاشة بترفض لون فاشل برسالة واضحة، والحفظ بيحدّث المتجر ≤ 60ث.

## Phase 2 — Storefront browsing
- [ ] **T201 P0** Next.js storefront: layout RTL، الخط، Theme من `/settings/public`.
- [ ] **T202 P0** Public API: categories/tree, products (فلاتر+facets+فرز), products/{slug}, search/suggest.
- [ ] **T203 P0** Header + MegaMenu + Footer + Bottom Nav للموبايل.
- [ ] **T204 P0** `ProductCard`, `PriceTag`, `DiscountBadge`, `StockBadge`, `ProductCarousel`.
- [ ] **T205 P0** صفحة PLP (FilterSidebar/Bottom Sheet، Chips، Pagination).
- [ ] **T206 P0** صفحة PDP (ImageGallery + Tabs **الوصف / المواصفات / الشحن والاسترجاع** + مشابهة + شريط سفلي للموبايل). تاب الشحن والاسترجاع من الصفحتين الثابتتين `shipping`/`returns`، وتاب المواصفات يختفي لو فاضي.
- [ ] **T207 P0** البحث العربي (BR-6): دالة `normalize_ar()` في Migration + `ArabicNormalizer` في C# بنفس الخوارزمية + `search_text` + trigram + Autocomplete. اختبارات بنفس الـ test vectors في الطرفين: «مدرسة»↔«مدرسه»، «مستشفى»↔«مستشفي»، «أحمد/إحمد/احمد»، تشكيل وتطويل، أرقام هندية.
- [ ] **T208 P1** SEO: metadata، sitemap، robots، JSON-LD.

## Phase 3 — Dynamic homepage
- [ ] **T301 P0** Entities: banners, home_sections, menu_items + Admin APIs + `/home`.
- [ ] **T302 P0** Admin: شاشة البانرز (رفع بنسب، شارة، ربط، جدولة، معاينة مقاسين).
- [ ] **T303 P0** Admin: Homepage Builder (سحب للترتيب، أنواع السيكشنز، إعدادات، معاينة، Publish).
- [ ] **T304 P0** Storefront: `HeroSlider` (peek + أسهم + نقاط + autoplay + swipe) و`PromoBannerRow` و`CampaignBanner`.
- [ ] **T305 P0** Cache + revalidate: النشر في الأدمن يحدّث المتجر ≤ 60ث.
- [ ] **T306 P1** جدولة البانرز/السيكشنز (Hosted Service) + قوائم الهيدر/الفوتر من الأدمن.

## Phase 4 — Cart & Orders (COD)
- [ ] **T401 P0** Cart store (localStorage) + CartDrawer + صفحة السلة + `/cart/validate`.
- [ ] **T402 P0** Shipping zones (رسوم + مدة فقط) + `/shipping/quote` + Admin CRUD. الشحن المجاني يُطبَّق من `store_settings.free_shipping_threshold` **فقط** (BR-3) — اختبار: مفيش أي قراءة لحد مجاني من مكان تاني.
- [ ] **T403 P0** Coupons: Admin CRUD + `/coupons/validate`.
- [ ] **T404 P0** `POST /orders` (BR-1/2/3/9): إعادة حساب الأسعار والشحن، تسجيل `orders.currency='EGP'`، **مفيش حساب ضريبة** (`total` نهائي)، خصم مخزون ذري وقت الإنشاء، `order_number_seq`، Snapshot الأصناف، سجل الحالة — **اختبار تزامن (100 طلب على صنف كميته 10 → 10 ينجحوا فقط)**.
- [ ] **T405 P0** Checkout + صفحة النجاح + `/orders/track`.
- [ ] **T406 P0** Admin الطلبات: قائمة/تفاصيل/Timeline/تغيير حالة/طباعة. قواعد الحالات: الإلغاء يرجّع المخزون كله (BR-2)، التأكيد/التجهيز لا يلمس المخزون، أول `delivered` يزيد `sales_count` مرة واحدة و`returned` ينقصه (BR-4) — اختبارات لكل انتقال، منها محاولة `delivered` مرتين لا تضاعف العدّاد.
- [ ] **T407 P1** حسابات العملاء + العناوين + المفضلة + طلباتي.
- [ ] **T408 P1** إشعار إيميل/WhatsApp بسيط عند طلب جديد (اختياري، خلف interface).

## Phase 5 — Dashboard & Settings
- [ ] **T501 P0** `StatCard`, `ChartCard`, `DonutChart`, `BarChart`, `Timeline`, `InsightPanel`.
- [ ] **T502 P0** Dashboard endpoints + الشاشة (4 StatCards، Donut حالات الطلبات + Insights، Sales chart، Overview + Timeline، Top products).
- [ ] **T503 P1** التقارير (مبيعات/منتجات/مخزون) + تصدير.
- [ ] **T504 P1** الإعدادات (هوية، Theme، عملة، تواصل) + الصفحات الثابتة + رسائل اتصل بنا.
- [ ] **T505 P1** المستخدمون والأدوار (مصفوفة صلاحيات).

## Phase 6 — Hardening
- [ ] **T601 P0** Rate limiting + Security headers + CORS + رفع ملفات آمن.
- [ ] **T602 P0** اختبارات E2E (Playwright): تصفح → سلة → طلب؛ أدمن: إضافة منتج → ظهوره في المتجر؛ تغيير بانر.
- [ ] **T603 P1** أداء: LCP/Lighthouse ≥ 90 للصفحة الرئيسية، فهارس DB، Cache.
- [ ] **T604 P1** Backups + Monitoring + خطة نشر.

## تعريف الإنجاز لكل مهمة
Swagger محدّث · اختبارات خضراء · مطابقة الـ Design System · تجربة RTL + موبايل · Migration تعمل على DB فاضية.
