# 11 — هوية المتجر (Runtime Store Identity)

> **القاعدة:** هوية المتجر (الاسم، اللوجو، الفافيكون، اللون الأساسي، الخط العربي) **تُدار من الأدمن وقت التشغيل**، والباقي (مسافات، radii، مقياس الخط، ظلال، حركة، breakpoints، الألوان المحايدة والدلالية) **وقت البناء** ولا يتغيّر من الأدمن.
> هذا الملف هو المرجع الوحيد للهوية، ومكمّل لـ **BR-8** في `01-constitution.md` §6. أي تعارض، §6 و BR-8 هو الصح.

## 1. ليه الفصل ده

| النوع | ليه | أمثلة |
|-------|-----|-------|
| **وقت التشغيل (من الأدمن)** | قيم هوية/محتوى بتتغيّر بدون كود، وبتتحكم فيها صاحب المتجر | اسم المتجر (ع/E)، لوجو، فافيكون، لون أساسي واحد، اختيار الخط العربي |
| **وقت البناء (كود + توكنز)** | قيم بنيوية، لو اتغيّرت لكل متجر يبقى كل component حالته غير قابلة للاختبار، وقاعدة "ممنوع قيم حرّة" تنكسر | spacing، radius، مقياس الخط، الظلال، الحركة، breakpoints، z-index، السلالم المحايدة والدلالية، accent، أيقونات، أنماط الصفحات |

السبب العملي: لو خلّينا كل حاجة من الأدمن، كل لون/مسافة في كل component بقت متغيّر بيئي، والـ ESLint rule اللي بتمنع الـ hex بقت بلا معنى، وضمان الـ WCAG AA بقى مستحيل. فاللي بيتغيّر من الأدمن هو **مدخل واحد** (لون أساسي واحد) + **مدخلات هوية نصية/صور**، والباقي مشتق أو ثابت.

## 2. الحقول اللي الأدمن بيتحكم فيها

| الحقل | النوع | إجباري | الافتراضي | قواعد |
|-------|------|--------|-----------|-------|
| `store_name_ar` | نص | ✅ | — | 2–80 حرف، يظهر في الهيدر/الفوتر/التاب/الفاتورة |
| `store_name_en` | نص | ❌ | فاضي | ≤ 80، لو فاضي يترجع العربي |
| `logo_url` | صورة | ❌ | فاضي = wordmark نصي | PNG/WebP/SVG، ≤ 512KB، عرض ≤ 1200px، خلفية شفافة مستحسنة. SVG يتحقق منه ويُعقَّم (ممنوع script/foreignObject) |
| `logo_square_url` | صورة (مشتقة) | ❌ | تتولد من اللوجو (قص مربع) | تُستخدم لـ OG image وللفافيكون الافتراضي |
| `favicon_url` | صورة | ❌ | يتولد من `logo_square_url` | PNG/ICO/SVG مربع 1:1، ≤ 100KB |
| `brand_color` | hex `#RRGGBB` | ✅ | `#1F57BE` (قيمة brand-600 الافتراضية في `03`) | فحص تباين إجباري — §4 |
| `font_family` | enum `store_font` | ✅ | `cairo` | من قائمة مقفولة: `cairo` / `ibm_plex_sans_arabic` / `tajawal`. مفيش رفع خطوط |

مش من ضمن الهوية في v1 (خارج النطاق صريحًا): لون accent، radius scale، dark mode toggle، رفع خطوط، تعدد الثيمات الموسمية. كلها مذكورة في `03` كتوكنز وقت بناء، ولو دخلت بعدين تدخل بنفس المسار (مدخل جديد في `store_identity` + مشتقات + فحص تباين + حقول في `GET /settings/public`).

## 3. التخزين (Schema — `07`)

جدول واحد بسطر واحد، مش key/value، عشان القيود تتفرض في الـ DB مش في الكود:

```sql
CREATE TYPE store_font AS ENUM ('cairo','ibm_plex_sans_arabic','tajawal');

CREATE TABLE store_identity (            -- سطر واحد فقط
  id              smallint PRIMARY KEY DEFAULT 1 CHECK (id = 1),
  store_name_ar   varchar(80)  NOT NULL,
  store_name_en   varchar(80),
  logo_url        text,
  logo_square_url text,
  favicon_url     text,
  brand_color     char(7)      NOT NULL DEFAULT '#1F57BE'
                               CHECK (brand_color ~ '^#[0-9A-Fa-f]{6}$'),
  font_family     store_font   NOT NULL DEFAULT 'cairo',
  created_at      timestamptz  NOT NULL DEFAULT now(),
  updated_at      timestamptz  NOT NULL DEFAULT now()
);
```

- السطر يُنشأ في الـ seed (`database/seed`) بقيم افتراضية = قيم `03`، فالمتجر شغال من أول migration بدون إعداد.
- الهوية **مش** في `store_settings`: `store_settings` تفضل key/value للإعدادات الحرة (اسم/تواصل/سوشيال/حد شحن مجاني)، والهوية كيان له قيود وفحص.
- كل تغيير يتسجل في `audit_logs` (`entity='store_identity'`, `changes` فيه القديم والجديد) عشان الرجوع لنسخة سابقة ممكن.

## 4. اشتقاق التوكنز وفحص التباين

### 4.1 الاشتقاق (دالة واحدة في الـ Domain)
من `brand_color` الواحد تتولد سلسلة brand-50…900 **بمزج ثابت** (مش تقدير بصري)، عشان النتيجة deterministic وقابلة للاختبار:

```
mix(c, target, t) = round(c_channel * (1 - t) + target_channel * t)   // لكل قناة r,g,b
```

| التوكن | القاعدة |
|--------|---------|
| `brand-600` | = `brand_color` (المرساة) |
| `brand-700` | `mix(600, #000, 0.12)` |
| `brand-800` | `mix(600, #000, 0.24)` |
| `brand-900` | `mix(600, #000, 0.40)` |
| `brand-500` | `mix(600, #FFF, 0.12)` |
| `brand-400` | `mix(600, #FFF, 0.26)` |
| `brand-300` | `mix(600, #FFF, 0.42)` |
| `brand-200` | `mix(600, #FFF, 0.58)` |
| `brand-100` | `mix(600, #FFF, 0.78)` |
| `brand-50`  | `mix(600, #FFF, 0.92)` |

- الاشتقاق يحصل **في السيرفر بس** (`BrandPalette.Derive()` في `Shop.Application`)، والعميل بياخد السلسلة جاهزة في `GET /settings/public`. ممنوع تكرار الخوارزمية في TypeScript.
- ربط الدلالات زي ما هو في `03` §3: `--brand = brand-600`، `--brand-hover = brand-700`، `--brand-soft = brand-50`، `--focus-ring = brand-500 @ 40%`؛ وفي الوضع الداكن: `--brand = brand-400`، `--brand-hover = brand-300`، `--brand-soft = brand-900`.

### 4.2 فحص التباين (بوابة إجبارية قبل الحفظ)
اللون يُقبل بس لو عدّى **كل** القواعد دي (WCAG 2.1 AA — `01` §5):

| # | الاستخدام | المقارنة | الحد |
|---|-----------|----------|-----|
| R1 | نص الزر الأساسي | `#FFFFFF` على `brand-600` | ≥ 4.5 |
| R2 | نص/رابط برند على سطح أبيض | `brand-600` على `#FFFFFF` | ≥ 4.5 |
| R3 | عنصر Sidebar النشط (الأدمن) | `brand-700` على `brand-50` | ≥ 4.5 |
| R4 | حلقة التركيز | `brand-500` على `#FFFFFF` | ≥ 3.0 |
| R5 | برند في الوضع الداكن | `brand-400` على `neutral-900` (`#0F172A`) | ≥ 4.5 |

- **الرفض** مش صامت: الـ API يرجّع `422` بكود `identity.contrast_failed`، وفيه `errors.rules[]` (كل قاعدة فاشلة + النسبة الفعلية + المطلوب) و**`suggestedBrandColor`**.
- **الاقتراح** يتولد بتعديل الإضاءة (L في HSL) خطوة 1% في الاتجاه اللي يحسّن القاعدة الفاشلة، لحد ما **كل** القواعد تعدّي، ويُختار أقرب L ناجح (أقصى 100 محاولة، deterministic). لو مفيش L ناجح (نادر جدًا) يرجّع رفض بدون اقتراح.
- اللون الرمادي (تشبّع ≈ 0) مسموح لو عدّى التباين؛ مفيش شرط على الـ hue.
- نفس الفحص يتاح **قبل** الحفظ عبر `POST /admin/settings/identity/preview` (بيدور نفس الاشتقاق والفحص ويرجّع التقرير بدون كتابة) — ده اللي بيغذي المعاينة الحية والعداد في شاشة الأدمن.

## 5. الوصول للمتجر بدون وميض (No FOUC)

1. **الحقن من السيرفر:** الـ root layout في المتجر (Server Component) بيقرأ `GET /api/v1/settings/public` وقت الطلب، ويحقن `<style id="store-theme">` جوه `<head>` **قبل** أي CSS بيتعرض، فيه سلسلة brand-* كاملة + `--font-arabic`. الـ `<html>` بيطلع من السيرفر بـ `lang="ar" dir="rtl"` + كلاس الخط المختار (`font-cairo` …).
2. **مفيش fetch من العميل للثيم:** الصفحة أول ما ترسم بترسم باللون والخط الصح، لأن القيم موجودة في الـ HTML نفسه. ممنوع `useEffect` يظبط الثيم بعد التحميل.
3. **الكاش:** الـ API بيكاش الرد في `IMemoryCache` (مفتاح `settings:public`)، والـ storefront بيجيب بـ `revalidate: 60` + tag `settings`. عند الحفظ الـ API بيبعت `POST {STOREFRONT_URL}/internal/revalidate` بـ `{tags:["settings"], secret}`، فالتغيير يظهر ≤ 60 ثانية (نفس معيار الصفحة الرئيسية، `02` §US-S1).
4. **الخط:** الثلاث خطوط self-hosted (woff2، subset عربي+لاتيني، ≤ 60KB لكل عائلة) في `packages/ui/src/tokens/fonts/`. الـ layout بيحط `<link rel="preload">` للخط المختار بس. كل عائلة ليها fallback بـ `size-adjust` مطابق عشان CLS يفضل تحت 0.1.
5. **الفافيكون:** من `metadata` في Next بقيمة `favicon_url` (أو المولّد من اللوجو).
6. **الفشل مغلق:** لو قراءة الإعدادات فشلت وقت SSR، الصفحة تُبنى على القيم الافتراضية في الكود (نفس قيم `03`) وتُسجّل الخطأ — ممنوع صفحة بيضاء أو انتظار.
7. **الأدمن كمان:** تطبيق الأدمن بيحقن نفس المتغيّرات في الـ layout بتاعه، فاللون واحد في التطبيقين ومفيش استثناء.

معيار القبول (T015): كونтекست متصفح جديد (كاش فاضي) بعد تغيير اللون — أول رسم بيطلع باللون الجديد (`getComputedStyle(document.documentElement).getPropertyValue('--brand-600')` = المحفوظ)، والـ HTML الراجع من السيرفر فيه `<style id="store-theme">`، و`<html>` عليه كلاس الخط الصح، وCLS < 0.1.

## 6. الـ API (`08`)

| Method | Path | الوصف |
|--------|------|-------|
| GET | `/settings/public` | يضيف `identity`: `{storeName, logoUrl, logoSquareUrl, faviconUrl, brandColor, brandScale:{50..900}, fontFamily}` + `freeShippingThreshold` |
| GET | `/admin/settings` | يرجّع `identity` كامل + `general` |
| PUT | `/admin/settings/identity` (`settings.write`) | يحدّث الهوية؛ `200` بالهوية + السلسلة المشتقة، أو `422` |
| POST | `/admin/settings/identity/preview` (`settings.write`) | نفس الـ body بدون حفظ → `{brandScale, contrast:{pass, rules[]}, suggestedBrandColor}` |
| POST | `/admin/settings/identity/logo` (multipart) | `{logoUrl, logoSquareUrl}` |
| POST | `/admin/settings/identity/favicon` (multipart) | `{faviconUrl}` |
| DELETE | `/admin/settings/identity/logo` | يرجع للـ wordmark |

أكواد الأخطاء: `identity.store_name_required`, `identity.brand_color_format`, `identity.contrast_failed` (فيه `suggestedBrandColor`), `identity.font_unknown`, `identity.logo_invalid`, `identity.favicon_invalid`.
كل حفظ ناجح = صف `audit_logs` بـ `entity='store_identity'` + إبطال كاش + revalidate للمتجر.

## 7. شاشة الأدمن (`05` §4.9)

الإعدادات ← **الهوية**: اسم المتجر (ع/E) · رفع لوجو (معاينة على 40/32px وخلفية فاتحة وغامقة) · فافيكون · منتقي لون أساسي · قائمة الخط (كل خيار بيتعرض بسطر معاينة بخطه) · **معاينة حية** (هيدر متجر مصغّر + زر أساسي + رابط + عنصر Sidebar نشط) · **عداد تباين** بيوضح كل قاعدة (R1…R5) ناجحة/فاشلة بالنسبة، وزر «استخدم اللون المقترح» لو اللون اترفض · «آخر تحديث» + مين عدّل. الحفظ فوري (مش Draft/Publish زي الصفحة الرئيسية) والتطبيق ≤ 60 ثانية.

## 8. البانرات والألوان الحرة (تسوية قاعدة "ممنوع hex")

قاعدة `03` §6.1 "ممنوع أي قيمة لون حرّة في الـ components" تفضل شغالة. الاستثناء الوحيد المسموح في النظام كله هو **`store_identity.brand_color`** لأنه مدخل واحد مفحوص بيولّد التوكنز (§4). وأي لون بيتحط من الأدمن في مكان تاني يبقى **مرجع لتوكن** مش قيمة:

- `banners.bg_color` و `badge_color` يتشالوا ويتحوّلوا لـ `bg_token` و `badge_token` من enum مقفول:
  `CREATE TYPE banner_token AS ENUM ('brand_soft','accent_soft','success_soft','warning_soft','danger_soft','neutral_soft','gradient_warm','gradient_cool');`
- كل توكن ليه تعريف واحد في `03` (خلفية + لون نص مقترن بيتحقق منه مرة واحدة وقت التصميم)، فمفيش hex جاي من الـ DB، والتباين مضمون.
- `GET /home` بيرجّع `bgToken`/`badgeToken` بدل `bgColor`/`badgeColor`، والفرونت بيحوّلهم لـ classes/tokens.

## 9. المهام (في `10` — Phase 1)

| ID | المهمة | معيار القبول |
|----|--------|--------------|
| T113 | `store_font` + `store_identity` + Migration + seed سطر افتراضي + `banners` tokens بدل hex | Migration تعمل على DB فاضية، والـ seed بيدي متجر شغال بالافتراضيات |
| T114 | `BrandPalette.Derive()` + `ContrastChecker` (WCAG) + اقتراح اللون | Unit tests بفيكتورز ثابتة: `#1F57BE` يعدّي كله؛ لون فاتح زي `#FFEB3B` يفشل R1/R2 ويطلع اقتراح بيعدّي |
| T115 | `GET /settings/public` بالـ identity + كاش + revalidate + `PUT /admin/settings/identity` + preview + رفع لوجو/فافيكون | اختبارات: 422 بالكود الصح، preview مطابق للـ Derive، الحفظ بيبطّل الكاش ويستدعي revalidate |
| T116 | حقن الثيم من السيرفر في المتجر والأدمن + تبديل الخط + الفافيكون | Playwright: أول رسم باللون والخط الجديدين، مفيش FOUC، CLS < 0.1 |
| T117 | شاشة «الهوية» في الأدمن (معاينة + عداد تباين + اقتراح + رفع) | الشاشة بتعرض R1…R5، واللون المرفوض بيتعرض باقتراح، والحفظ بيحدّث المتجر ≤ 60 ث |
