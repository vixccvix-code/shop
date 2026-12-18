# 10 — Tasks

الصيغة: `[ID] (أولوية P0/P1/P2) — المهمة — معيار القبول`. نفّذ بالترتيب؛ كل Phase يقفل قبل اللي بعده.

## Phase 0 — Foundation
- [ ] **T001 P0** إنشاء monorepo (`frontend/`, `backend/`, `database/`, `specs/`) + pnpm/turbo + `.editorconfig` — يبني من الصفر بأمر واحد.
- [ ] **T002 P0** `docker-compose.yml` (postgres:17, minio, pgadmin اختياري) — `docker compose up` يشغّل DB.
- [ ] **T003 P0** Solution ASP.NET: Domain/Application/Infrastructure/Api + Swagger + Serilog + Health + ProblemDetails — `/swagger` و `/health` شغالين.
- [ ] **T004 P0** EF Core + Npgsql + أول Migration (Identity) + Seed (Admin + Roles + Permissions).
- [ ] **T005 P0** Auth: login/refresh/logout + Policies بالصلاحيات — اختبار تكامل لدخول أدمن.
- [ ] **T006 P0** `packages/ui`: tokens.css + tailwind preset من `03-design-system.md` + ESLint rule لمنع hex.
- [ ] **T007 P0** Primitives: Button, Input, Select, Checkbox, Switch, Badge, Card, Dialog, Drawer, Tabs, Toast, Skeleton — كلها في Storybook بحالاتها + RTL.
- [ ] **T008 P0** توليد `api-client` من OpenAPI + سكربت `pnpm gen:api`.
- [ ] **T009 P1** CI (build/test/lint) + Docker images.

## Phase 1 — Catalog & Admin core
- [ ] **T101 P0** Entities+Migrations: brands, categories, products, product_categories, product_images, tags, stock_movements (من `07`).
- [ ] **T102 P0** Application: Commands/Queries + Validators للمنتجات (حساب `sale_price`، التحقق من الخصم).
- [ ] **T103 P0** `IFileStorage` + رفع الصور + توليد thumb/md/lg WebP.
- [ ] **T104 P0** Controllers الأدمن: products/categories/brands/tags/inventory (حسب `08`).
- [ ] **T105 P0** `AdminShell` (Sidebar RTL قابل للطي + Topbar + Breadcrumb + ⌘K).
- [ ] **T106 P0** `DataTable` عام (فرز/فلاتر/اختيار/Pagination/Skeleton/Empty).
- [ ] **T107 P0** شاشة قائمة المنتجات + Bulk actions + Inline stock/price.
- [ ] **T108 P0** نموذج المنتج (كل البطاقات + ImageUploader بالسحب + sticky save).
- [ ] **T109 P1** شجرة الأقسام (drag & drop) + البراندات + الوسوم.
- [ ] **T110 P1** شاشة المخزون + Drawer سجل الحركة.
- [ ] **T111 P1** استيراد/تصدير Excel + قالب.
- [ ] **T112 P1** Audit Log middleware.

## Phase 2 — Storefront browsing
- [ ] **T201 P0** Next.js storefront: layout RTL، الخط، Theme من `/settings/public`.
- [ ] **T202 P0** Public API: categories/tree, products (فلاتر+facets+فرز), products/{slug}, search/suggest.
- [ ] **T203 P0** Header + MegaMenu + Footer + Bottom Nav للموبايل.
- [ ] **T204 P0** `ProductCard`, `PriceTag`, `DiscountBadge`, `StockBadge`, `ProductCarousel`.
- [ ] **T205 P0** صفحة PLP (FilterSidebar/Bottom Sheet، Chips، Pagination).
- [ ] **T206 P0** صفحة PDP (ImageGallery + Tabs + مشابهة + شريط سفلي للموبايل).
- [ ] **T207 P0** البحث العربي: `search_text` + trigram + Autocomplete — اختبارات (أ/إ/آ، ة/ه، ى/ي، تشكيل).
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
- [ ] **T402 P0** Shipping zones + `/shipping/quote` + Admin CRUD.
- [ ] **T403 P0** Coupons: Admin CRUD + `/coupons/validate`.
- [ ] **T404 P0** `POST /orders`: إعادة حساب الأسعار، خصم مخزون ذري، `order_number_seq`، Snapshot الأصناف، سجل الحالة — **اختبار تزامن (100 طلب على صنف كميته 10 → 10 ينجحوا فقط)**.
- [ ] **T405 P0** Checkout + صفحة النجاح + `/orders/track`.
- [ ] **T406 P0** Admin الطلبات: قائمة/تفاصيل/Timeline/تغيير حالة/إلغاء يرجّع المخزون/طباعة.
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
