# 09 — Plan (خطة التنفيذ)

## Phases

### Phase 0 — الأساس (أسبوع)
- Monorepo + Docker compose (Postgres, MinIO) + CI.
- Solution ASP.NET بالـ 4 طبقات + Swagger + Serilog + Health + ProblemDetails.
- Identity + JWT + الأدوار/الصلاحيات + Seed للأدمن.
- `packages/ui`: Tokens + Tailwind preset + Button/Input/Card + Storybook + RTL setup.
- توليد API client من OpenAPI.
**مخرج:** تسجيل دخول أدمن شغال + صفحة فاضية بالـ AdminShell.

### Phase 1 — الكتالوج + الأدمن الأساسي (2 أسبوع)
- Entities/Migrations: brands, categories, products, images, tags, stock_movements.
- API: CRUD منتجات/أقسام/براندات/وسوم + رفع الصور + مخزون.
- Admin UI: DataTable المنتجات، نموذج المنتج، شجرة الأقسام، شاشة المخزون.
- Import/Export Excel.
**مخرج:** أدخل 200 منتج من الأدمن بالصور.

### Phase 2 — المتجر: التصفح (2 أسبوع)
- Header/MegaMenu/Footer، صفحة القسم (PLP + فلاتر)، صفحة المنتج (PDP)، البحث العربي.
- ProductCard، Carousel، Skeletons، SEO (meta, sitemap, JSON-LD).
**مخرج:** تصفح كامل للكتالوج على موبايل وديسكتوب.

### Phase 3 — الصفحة الرئيسية الديناميكية (1.5 أسبوع)
- banners + home_sections + `/home` + كاش + revalidate.
- Admin: شاشة البانرز + Homepage Builder + المعاينة + الجدولة.
- Storefront: HeroSlider, PromoBanner, CampaignBanner, ProductCarousel (كل المصادر).
**مخرج:** الأدمن يغيّر الصفحة الرئيسية بالكامل وتظهر في المتجر.

### Phase 4 — السلة والطلبات (2 أسبوع)
- Cart (client) + validate، الكوبونات، مناطق الشحن، إنشاء الطلب (COD) بخصم مخزون ذري، رقم الطلب.
- Checkout + صفحة النجاح + التتبع.
- Admin: الطلبات (قائمة/تفاصيل/حالات/Timeline/طباعة)، الكوبونات، الشحن.
- حسابات العملاء + المفضلة + العناوين.
**مخرج:** دورة شراء كاملة من الضيف حتى التسليم.

### Phase 5 — الداشبورد والتقارير والإعدادات (1 أسبوع)
- Dashboard (KPIs + Donut + Sales chart + Insights + Timeline).
- التقارير، الإعدادات (Theme/عملة/تواصل)، القوائم والصفحات الثابتة، المستخدمون والصلاحيات، Audit Log.

### Phase 6 — التجهيز للإنتاج (1 أسبوع)
- اختبارات التحميل، الأمان (rate limit, headers)، Backups، Monitoring، Staging → Production، توثيق.

## ترتيب القرارات المفتوحة (تتحسم قبل Phase 0)
1. **العملة والدولة** (SAR / EGP …) ← تؤثر على المناطق والتنسيق.
2. **اسم المتجر + اللوجو + لون الـ Brand** (القيم الحالية في الـ Design System مؤقتة).
3. **الخط** (Cairo / IBM Plex Sans Arabic / Tajawal).
4. **هل الأدمن تطبيق منفصل أم داخل نفس Next؟** (التوصية: تطبيق منفصل في نفس الـ monorepo).
5. **تخزين الصور:** S3/MinIO أم مجلد محلي؟
6. **لغتين من أول يوم؟** (التوصية: العربية فقط في UI، وجاهزية الإنجليزية في DB/i18n).

## المخاطر
| الخطر | المعالجة |
|-------|----------|
| Overselling عند طلبات متزامنة | UPDATE شرطي + Transaction + اختبار تزامن |
| البحث العربي ضعيف | تطبيع النص + trigram + اختبارات كلمات حقيقية |
| صور بانرز غلط المقاس | تحقق نسب في الرفع + crop + معاينة |
| تضخم الـ UI بدون نظام | Design Tokens + lint يمنع القيم الحرّة |
