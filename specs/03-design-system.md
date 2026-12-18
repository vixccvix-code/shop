# 03 — Design System (قابل للتوسّع)

> **القاعدة الذهبية:** الشكل كله يتحكم فيه ملف Tokens واحد. لتغيير هوية المتجر تعدّل Tokens فقط ولا تلمس الـ Components.
> التطبيقين (storefront + admin) يشاركوا نفس الـ Tokens والـ Primitives عبر package مشترك `packages/ui`.

## 1. البنية (Layers)

```
Layer 1  Primitive Tokens   ← قيم خام (ألوان، مقاسات)           لا تُستخدم مباشرة في الـ components
Layer 2  Semantic Tokens    ← معنى (surface, text, brand, danger) ← هذه اللي تُستخدم
Layer 3  Component Tokens   ← خاصة بمكوّن (button.radius, card.shadow)
Layer 4  Components         ← Button, Card, ProductCard...
Layer 5  Patterns/Templates ← HomeSection, DataTable page, Form page
```

التنفيذ: CSS Variables في `tokens.css` + ربطها في `tailwind.config` (`colors: { brand: 'rgb(var(--brand-500) / <alpha-value>)' }`). الوضع الداكن = إعادة تعريف الـ Semantic فقط.

**هوية المتجر من الأدمن (BR-8، `11`):** الأدمن بيتحكم في مدخل واحد للون — `store_identity.brand_color`. السيرفر بيشتق منه سلسلة brand-50…900 بمزج ثابت (`BrandPalette.Derive()`)، وبيعدّي بوابة تباين WCAG قبل الحفظ، والـ storefront والأدمن بيحقنوا الناتج كـ CSS variables من الـ SSR في `<head>` قبل أي رسم (مفيش وميض، مفيش طلب ثيم من العميل). الخط العربي كمان من الأدمن (3 عائلات self-hosted).

**اللي مش من الأدمن:** spacing، radius، مقياس الخط، الظلال، الحركة، breakpoints، z-index، السلالم المحايدة والدلالية، accent، توكنز المكوّنات. دي وقت البناء، ولو اتغيّرت لكل متجر تبقى كل حالة في كل component غير قابلة للاختبار وقاعدة «ممنوع قيم حرّة» بلا معنى.

## 2. Primitive Tokens

### الألوان
| Scale | 50 | 100 | 200 | 300 | 400 | 500 | 600 | 700 | 800 | 900 |
|-------|----|-----|-----|-----|-----|-----|-----|-----|-----|-----|
| **Brand (أزرق)** | #EEF4FF | #DCE8FF | #B9D2FF | #8CB4FF | #5C93F5 | #2F6FDE | #1F57BE | #1B4A9E | #183F82 | #14315F |
| **Accent (وردي/بنفسجي للعروض)** | #FDF2F8 | #FCE7F3 | #F9CFE8 | #F4A8D4 | #EB78B8 | #D94A99 | #B8337D | #922A65 | #732553 | #4D1936 |
| **Price/Danger (أحمر)** | #FEF2F2 | #FEE2E2 | #FECACA | #FCA5A5 | #F87171 | #E11D48 | #BE123C | #9F1239 | #881337 | #4C0519 |
| **Success (أخضر)** | #ECFDF5 | #D1FAE5 | #A7F3D0 | #6EE7B7 | #34D399 | #16A34A | #15803D | #166534 | #14532D | #052E16 |
| **Warning (كهرماني)** | #FFFBEB | #FEF3C7 | #FDE68A | #FCD34D | #FBBF24 | #F59E0B | #D97706 | #B45309 | #92400E | #78350F |
| **Neutral** | #F8FAFC | #F1F5F9 | #E2E8F0 | #CBD5E1 | #94A3B8 | #64748B | #475569 | #334155 | #1E293B | #0F172A |

> ملاحظة: القيم دي هي **الافتراضيات وقت البناء**، وسلسلة Brand تحديدًا هي القيمة الافتراضية لـ `store_identity.brand_color` (`#1F57BE`). اللون الفعلي للمتجر بييجي من الأدمن وقت التشغيل وبيولّد السلسلة بنفس خطوات `11` §4.1 — فمتعدّلش السلسلة يدوي عشان تغيّر هوية متجر.

### Typography
- **Arabic:** `Cairo` أو `IBM Plex Sans Arabic` أو `Tajawal` — **يُختار من الأدمن وقت التشغيل** (`store_identity.font_family`، BR-8)، والتلاتة self-hosted (woff2 subset، ≤ 60KB للعائلة). Latin: `Inter`.
- Fallback: `system-ui, 'Segoe UI', Tahoma, sans-serif`.
- Scale (px / line-height): `xs 12/16` · `sm 14/20` · `base 16/24` · `lg 18/28` · `xl 20/28` · `2xl 24/32` · `3xl 30/36` · `4xl 36/44`.
- Weights: 400 / 500 / 600 / 700. الأرقام: `font-variant-numeric: tabular-nums` للأسعار والجداول.
- الأرقام: تُعرض لاتينية (0-9) أو هندية حسب إعداد المتجر (`numberingSystem`).

### Spacing (4px base)
`0, 2, 4, 6, 8, 12, 16, 20, 24, 32, 40, 48, 64, 80, 96`

### Radius
`sm 6` · `md 10` · `lg 14` · `xl 20` · `2xl 28` · `full 9999`
(الكروت مستديرة بنعومة: Card = `lg`/`xl`، البانرز = `xl`، الأزرار = `md`، الـ Pills = `full`).

### Shadow / Elevation
- `e0` بدون · `e1` 0 1px 2px rgb(15 23 42/.06) · `e2` 0 4px 12px rgb(15 23 42/.08) · `e3` 0 12px 32px rgb(15 23 42/.12)
- حدود ناعمة: `border 1px solid neutral-200` على الكروت.

### Motion
`fast 120ms` · `base 200ms` · `slow 320ms` · easing `cubic-bezier(.2,.8,.2,1)`. احترم `prefers-reduced-motion`.

### Breakpoints
`sm 360` · `md 768` · `lg 1024` · `xl 1280` · `2xl 1536` — Container max `1320px` للمتجر، الأدمن fluid.

### Z-index
`dropdown 1000` · `sticky 1100` · `drawer 1200` · `modal 1300` · `toast 1400`

## 3. Semantic Tokens

| Token | Light | Dark |
|-------|-------|------|
| `--bg-page` | neutral-50 | neutral-900 |
| `--bg-surface` | #FFFFFF | neutral-800 |
| `--bg-subtle` | neutral-100 | neutral-700/50 |
| `--border` | neutral-200 | neutral-700 |
| `--text-primary` | neutral-900 | neutral-50 |
| `--text-secondary` | neutral-600 | neutral-300 |
| `--text-muted` | neutral-500 | neutral-400 |
| `--brand` / `--brand-hover` / `--brand-soft` | brand-600 / brand-700 / brand-50 | brand-400 / brand-300 / brand-900 |
| `--accent` | accent-500 | accent-400 |
| `--price` | danger-600 | danger-400 |
| `--discount-badge-bg` / `-fg` | danger-600 / #fff | danger-500 / #fff |
| `--success`, `--warning`, `--danger` (+ `-soft` للخلفيات) | scale-600 / scale-50 | scale-400 / scale-900 |
| `--focus-ring` | brand-500 @ 40% | brand-400 @ 50% |

## 4. Components (المكتبة)

### 4.1 Primitives (مشتركة)
Button (variants: primary / secondary / outline / ghost / danger / link — sizes: sm / md / lg / icon — states: hover, active, focus, disabled, loading) · IconButton · Input · Textarea · Select · Combobox · Checkbox · Radio · Switch · Slider (price range) · DatePicker · FileUpload/ImageUploader · Badge · Pill · Tag · Avatar · Tooltip · Popover · Dropdown Menu · Modal/Dialog · Drawer/Sheet · Tabs · Accordion · Breadcrumb · Pagination · Skeleton · Spinner · Toast · Alert · EmptyState · Divider · ProgressBar · Stepper.

### 4.2 Storefront Components
| Component | الوصف |
|-----------|-------|
| `Header` | شريط علوي (اختيار التوصيل/اللغة/دخول) + لوجو + بحث كبير + أيقونات (مفضلة، سلة بعدّاد) + `MegaMenu` |
| `MegaMenu` | قائمة أقسام بأعمدة، تفتح عند hover (ديسكتوب)، Drawer (موبايل) |
| `HeroSlider` | بانرز بأسهم جانبية دائرية + نقاط، autoplay 5s، swipe، صورتين (desktop/mobile) |
| `PromoBanner` | بانر بخلفية متدرجة لونية + صورة منتج + نص + شارة سعر/خصم على الزاوية |
| `DiscountBadge` | شارة حمراء بزاوية مائلة/ريبون: «بأسعار تبدأ من 99 ج.م» أو «خصم حتى 40%» |
| `SectionHeader` | عنوان القسم (بداية) + «مشاهدة الكل» (نهاية) |
| `ProductCarousel` | سلايدر كروت بأسهم + scroll-snap |
| `ProductCard` | صورة مربعة · قلب المفضلة أعلى البداية · شارات · براند · اسم · سعر أحمر + قديم مشطوب · زر `+` دائري أزرق |
| `PriceTag` | السعر الحالي + القديم + نسبة الخصم (يحسب تلقائيًا) |
| `QuantityStepper` | − 1 + |
| `StockBadge` | متوفر / كمية محدودة / نفد |
| `CartDrawer` + `CartLine` | عناصر السلة + المجموع + زر إتمام الطلب |
| `FilterSidebar` | فلاتر (Accordion) — في الموبايل Bottom Sheet |
| `ImageGallery` | صورة كبيرة + thumbnails + zoom |
| `OrderSummary`, `AddressForm`, `Footer` | |

### 4.3 Admin Components
| Component | الوصف |
|-----------|-------|
| `AdminShell` | Sidebar + Topbar + Content. الـ Sidebar يمين (RTL) بخلفية فاتحة، عنصر نشط بخلفية `brand-soft` وحدّ لوني. قابل للطي (icons only). |
| `Topbar` | زر طي القائمة، Breadcrumb، بحث عام (⌘K)، إشعارات، قائمة المستخدم |
| `TabsBar` | تبويبات علوية للصفحات المفتوحة مؤخرًا (مثلًا «المنتجات» / «تفاصيل طلب #123») — اختياري |
| `StatCard` | أيقونة داخل مربع ملوّن ناعم + عنوان + رقم كبير + سطر فرعي («جديد: 34») + سهم فتح ↗ |
| `ChartCard` | بطاقة بعنوان + وصف + أداة (فلتر الفترة) + رسم |
| `DonutChart` | مع نص مركزي («إجمالي الطلبات») وقائمة مفتاح جانبية بأرقام |
| `BarChart` / `LineChart` / `Sparkline` | بألوان الـ Tokens |
| `DataTable` | فرز، فلاتر، اختيار صفوف، أعمدة قابلة للإخفاء، Pagination، Bulk actions bar، Row actions، Skeleton |
| `FilterBar` | بحث + Chips فلاتر + Date range |
| `StatusPill` | حالة الطلب بلون ناعم + نقطة |
| `FormSection` | بطاقة بعنوان + شبكة حقول (12 columns) |
| `ImageUploader` | سحب وإفلات + ترتيب + تحديد رئيسية + crop |
| `Reorderable List` | سحب وإفلات (للأقسام، السيكشنز، الصور) |
| `Timeline` | سجل حالات الطلب/حركة المخزون (نقاط + خط + وقت) |
| `InsightPanel` | صندوق تنبيهات ذكية («5 منتجات قاربت على النفاد») |
| `ConfirmDialog`, `Toast`, `EmptyState` | |

## 5. الأنماط (Patterns)
- **صفحة قائمة:** PageHeader (عنوان + زر إضافة) ← FilterBar ← DataTable.
- **صفحة نموذج:** PageHeader (حفظ/إلغاء sticky) ← عمودين: الأساسي (2/3) + الجانبي (1/3: الحالة، الصور، التصنيف).
- **Homepage Builder:** قائمة السيكشنز يمين + معاينة حيّة يسار.
- حالات كل شاشة: Loading (Skeleton) · Empty · Error · Success — إجباري.

## 6. قواعد التوسّع (Scalability Rules)
1. **ممنوع** القيم الحرّة: كل لون/مسافة/radius من Token. ESLint rule تمنع hex داخل `className`/styles. الاستثناء الوحيد: لون الهوية الواحد القادم من `store_identity` (BR-8)، وألوان البانرات بقت **توكنز** (`bgToken`/`badgeToken`) مش hex — `11` §8.
2. Component جديد = ملف + Story (Storybook) + حالاته + اختبار بصري.
3. كل Component يقبل `className` و `variant` عبر `cva` (class-variance-authority) — إضافة variant لا تكسر القديم.
4. أي نمط يتكرر ≥ 3 مرات يتحول Pattern في `packages/ui`.
5. إضافة Theme جديد (مثلًا موسم رمضان/الجمعة البيضاء) = ملف tokens جديد يعيد تعريف الـ Semantic فقط.
6. الأيقونات: مكتبة واحدة (Lucide) — بحجم/stroke موحّد (20px / 1.75).
7. الصور: نسب ثابتة (`1:1` منتجات، `3:1` Hero ديسكتوب، `1.2:1` Hero موبايل، `2:1` Promo) وتُعرّف Tokens `aspect-*`.
8. الـ i18n: كل نص من ملفات ترجمة، لا نص مكتوب داخل component.
9. **المال (BR-1):** دالة واحدة `formatMoney(amount, currency = 'EGP')` في `packages/ui` (على `Intl.NumberFormat('ar-EG', { style:'currency', currency })`) → «٩٩٫٠٠ ج.م» أو بأرقام لاتينية حسب `numbering_system`. ممنوع تنسيق أسعار يدوي أو كتابة «ج.م» كنص داخل component. الطلبات تمرّر `order.currency`، والكتالوج يستخدم الافتراضي EGP.
10. **بوابة التباين:** أي component جديد بيتحقق على السلسلة المشتقة من لون الهوية (R1…R5 في `11` §4.2) في الوضع الفاتح والغامق، مش على اللون الافتراضي — اختبار التباين جزء من Definition of Done (`01` §7).

## 7. هيكل الـ package

```
packages/ui/
  src/
    tokens/        tokens.css, tailwind-preset.ts, themes/{light,dark,ramadan}.css
    primitives/    button/, input/, ...
    storefront/    product-card/, hero-slider/, mega-menu/, ...
    admin/         admin-shell/, stat-card/, data-table/, ...
  .storybook/
```
