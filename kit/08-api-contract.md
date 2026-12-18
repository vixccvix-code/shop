# 08 — API Contract (REST)

- Base: `/api/v1` — **كل المسارات في الملف ده نسبة له** (الجداول تكتب `/home` وتقصد `/api/v1/home`، و`/admin/...` تقصد `/api/v1/admin/...`). الإصدار في الـ URL عبر Asp.Versioning. JSON.
- كل المبالغ بالجنيه المصري (EGP)؛ الطلبات ترجّع `currency` (BR-1). كل الـ ids = `uuid`. أسماء الحقول camelCase. التواريخ ISO-8601 UTC.
- الأخطاء: `application/problem+json` → `{ type, title, status, detail, code, errors:{field:[msg]} }`.
- Pagination: `?page=1&pageSize=24` → `{ items:[], page, pageSize, total }`.
- اللغة: الهيدر `Accept-Language: ar|en` يحدد الحقول المرجّعة (`name`) مع بقاء `nameAr/nameEn` في الأدمن.
- Auth: `Authorization: Bearer <jwt>`. الأدمن: `/api/v1/admin/*`.
- مصدر الحقيقة = Swagger (`/swagger/v1/swagger.json`) والفرونت يولّد منه الـ client.

## 1. Public (المتجر)

### الصفحة الرئيسية والمحتوى
| Method | Path | الوصف |
|--------|------|-------|
| GET | `/home` | كل السيكشنز المفعّلة مرتبة، مع بياناتها جاهزة (بانرز/منتجات) — استدعاء واحد |
| GET | `/menus/{code}` | قائمة الهيدر/الفوتر (شجرة) |
| GET | `/categories/tree` | شجرة الأقسام للـ Mega Menu |
| GET | `/brands` | البراندات |
| GET | `/pages/{slug}` | صفحة ثابتة |
| GET | `/settings/public` | `identity` (اسم المتجر، لوجو، فافيكون، `brandColor`، `brandScale` 50…900، `fontFamily`)، `freeShippingThreshold`، تواصل (العملة ثابتة EGP). كاش 60ث + revalidate عند الحفظ (BR-8) |
| POST | `/contact` | رسالة اتصل بنا |

مثال `GET /home`:
```json
{
  "sections": [
    { "id":"…","type":"hero_slider","title":null,
      "banners":[{ "id":"…","imageDesktopUrl":"…","imageMobileUrl":"…","title":"تشكيلة الموسم الجديدة","buttonText":"تسوق الآن","badgeText":"بأسعار تبدأ من 99 ج.م","bgToken":"accent_soft","link":{"type":"category","target":"new-arrivals"} }] },
    { "id":"…","type":"product_carousel","title":"روتينك اليومي بأقل سعر","seeAllLink":"/plp/flash-sales",
      "products":[ /* ProductCard[] */ ] }
  ]
}
```

### المنتجات
| Method | Path | الوصف |
|--------|------|-------|
| GET | `/products` | قائمة + فلاتر: `categoryId/categorySlug, brandId, minPrice, maxPrice, onSale, inStock, tag, q, sort(newest\|price_asc\|price_desc\|discount\|best_selling), page, pageSize` — ترجع `facets` (براندات/نطاق سعر/عدّادات) |
| GET | `/products/{slug}` | تفاصيل منتج + صور + أقسام + `specifications[]` + مشابهة. (تاب «الشحن والاسترجاع» من `/pages/shipping` و`/pages/returns` — مش من المنتج) |
| GET | `/search/suggest?q=` | اقتراحات (منتجات/أقسام/براندات) |
| GET | `/categories/{slug}` | بيانات قسم + breadcrumb |

`ProductCard`:
```json
{ "id":"…","slug":"…","name":"…","brand":{"id":"…","name":"…"},
  "imageUrl":"…","price":69.00,"salePrice":45.00,"discountPercent":35,
  "stockStatus":"in_stock|low|out","badges":["new","best_seller"],"isWishlisted":false }
```

### السلة والطلبات
| Method | Path | الوصف |
|--------|------|-------|
| POST | `/cart/validate` | يستقبل `[{productId, qty}]` ويرجع الأسعار الحالية والتوفر والمجاميع (السلة نفسها على العميل) |
| POST | `/coupons/validate` | `{code, subtotal}` → قيمة الخصم |
| GET | `/shipping/quote?city=&area=&subtotal=` | رسوم المنطقة، مع تطبيق `free_shipping_threshold` من الإعدادات (المصدر الوحيد، BR-3): لو `subtotal` ≥ الحد → `fee = 0` |
| GET | `/shipping/zones` | المدن/المناطق المتاحة |
| POST | `/orders` | إنشاء طلب (COD) — Rate limited |
| GET | `/orders/track?orderNumber=&phone=` | تتبع للضيف |

`POST /orders` body:
```json
{ "customer":{"name":"…","phone":"…","email":null},
  "address":{"city":"…","area":"…","line":"…"},
  "notes":"…","couponCode":null,
  "items":[{"productId":"…","quantity":2}] }
```
الـ Response `201`: `{ orderNumber, total, currency: "EGP", status }`.
أخطاء: `stock.insufficient` (يرجع الأصناف المتأثرة)، `coupon.invalid`, `shipping.unavailable`.
السيرفر **يعيد حساب كل الأسعار** (والشحن المجاني) ولا يثق بأي سعر من العميل، ويسجّل `orders.currency = 'EGP'`، ويخصم المخزون داخل Transaction واحدة (BR-1, BR-2, BR-3). **مفيش ضريبة**: `total` نهائي وشامل أي ضريبة، ومفيش حقل `tax` (BR-9).

### الحساب (Customer)
| Method | Path |
|--------|------|
| POST | `/auth/register` · `/auth/login` · `/auth/refresh` · `/auth/logout` · `/auth/forgot-password` · `/auth/reset-password` |
| GET/PUT | `/me` |
| GET/POST/PUT/DELETE | `/me/addresses[/{id}]` |
| GET | `/me/orders` · `/me/orders/{id}` |
| GET | `/me/wishlist` |
| PUT/DELETE | `/me/wishlist/{productId}` |

## 2. Admin (`/admin/*`) — كلها محمية

الصلاحيات بين أقواس.

### Dashboard
| GET `/admin/dashboard/summary` | KPIs اليوم + مقارنة |
| GET `/admin/dashboard/sales?range=7d\|30d\|90d` | سلسلة المبيعات |
| GET `/admin/dashboard/order-status` | توزيع الحالات (Donut) |
| GET `/admin/dashboard/top-products` · `/recent-orders` · `/insights` | |

### Products (`products.read/write`)
| Method | Path |
|--------|------|
| GET | `/admin/products` (فلاتر + بحث + فرز + pagination) |
| GET | `/admin/products/{id}` |
| POST | `/admin/products` |
| PUT | `/admin/products/{id}` |
| DELETE | `/admin/products/{id}` (soft) |
| PATCH | `/admin/products/{id}/status` · `/price` · `/stock` (تعديل سريع inline) |
| POST | `/admin/products/bulk` `{ids, action:"publish|unpublish|delete|price_percent|move_category", payload}` |
| POST | `/admin/products/{id}/images` (multipart) · PUT `/images/order` · DELETE `/images/{imageId}` · PUT `/images/{imageId}/main` |
| POST | `/admin/products/import` (xlsx/csv) → `{jobId}` · GET `/import/{jobId}` · GET `/admin/products/export` · GET `/admin/products/import-template` |

Product body (مختصر):
```json
{ "sku":"…","barcode":"…","nameAr":"…","nameEn":"…","slug":"…","brandId":"…",
  "descriptionAr":"…",
  "specifications":[{"labelAr":"الخامة","valueAr":"قطن","labelEn":"Material","valueEn":"Cotton"}],
  "price":69.00,"discount":{"type":"percent","value":35,"startsAt":null,"endsAt":null},
  "stockQty":120,"lowStockThreshold":5,"categoryIds":["…"],"primaryCategoryId":"…",
  "tagIds":["…"],"status":"published","seo":{"title":"…","description":"…"} }
```
الـ `salePrice` يحسبه السيرفر.

### Catalog structure
`/admin/categories` (GET tree, POST, PUT `/{id}`, DELETE, PUT `/reorder` — `categories.write`)
`/admin/brands` (CRUD) · `/admin/tags` (CRUD)

### Inventory (`inventory.write`)
GET `/admin/inventory` · PATCH `/admin/inventory/{productId}` `{delta|setTo, reason, note}` · GET `/admin/inventory/{productId}/movements`

### Banners & Homepage (`banners.write`, `homepage.write`)
| Method | Path |
|--------|------|
| GET/POST | `/admin/banners` |
| GET/PUT/DELETE | `/admin/banners/{id}` |
| POST | `/admin/banners/upload` (multipart: desktop/mobile) |
| GET | `/admin/home/sections` |
| POST | `/admin/home/sections` |
| PUT/DELETE | `/admin/home/sections/{id}` |
| PUT | `/admin/home/sections/reorder` `{ids:[…]}` |
| POST | `/admin/home/publish` (يمسح الكاش + يستدعي revalidate للمتجر) |

body البانر: `bgToken` و `badgeToken` من `banner_token` (`brand_soft|accent_soft|success_soft|warning_soft|danger_soft|neutral_soft|gradient_warm|gradient_cool`) — **مفيش hex من الأدمن** (BR-8، `11` §8).
| GET | `/admin/home/preview` (نفس شكل `/home` لكن يشمل الغير منشور) |

### Orders (`orders.read/manage`)
GET `/admin/orders` (status, from, to, q) · GET `/admin/orders/{id}` · POST `/admin/orders/{id}/status` `{toStatus, note}` · PATCH `/admin/orders/{id}/note` · GET `/admin/orders/{id}/invoice` (PDF) · GET `/admin/orders/export`
قواعد الانتقال: `new→confirmed→processing→out_for_delivery→delivered`، و`cancelled` من أي حالة قبل `delivered`، و`returned` بعد `delivered` فقط.
- **المخزون (BR-2):** يُخصم عند **إنشاء الطلب** ويُرجَع كله عند `cancelled`. `returned` لا يرجّع تلقائيًا (تعديل يدوي من `/admin/inventory` بسبب `return`). التأكيد والتجهيز لا يلمسوا المخزون.
- **`sales_count` (BR-4):** يزيد عند أول انتقال إلى `delivered` وينقص عند `returned`، في نفس Transaction تغيير الحالة.
- كل انتقال يسجّل صف في `order_status_history`.

### Others
- `/admin/customers` (GET, GET `/{id}`, PATCH `/{id}/block`)
- `/admin/coupons` (CRUD)
- `/admin/shipping-zones` (CRUD)
- `/admin/menus/{code}` (GET, PUT كامل الشجرة)
- `/admin/pages` (CRUD)
- `/admin/messages` (GET, PATCH read)
- `/admin/settings` (GET → `{identity, general}`؛ PUT بالمفاتيح لـ `general` فقط)
- `/admin/settings/identity` (PUT — `settings.write`) — body `{storeNameAr, storeNameEn, logoUrl?, faviconUrl?, brandColor, fontFamily}` → `200` بالهوية + `brandScale`، أو `422`:
  `identity.store_name_required` · `identity.brand_color_format` · `identity.contrast_failed` (فيه `errors.rules[]{rule,ratio,required}` و `suggestedBrandColor`) · `identity.font_unknown`
- `/admin/settings/identity/preview` (POST — نفس الـ body بدون حفظ) → `{brandScale, contrast:{pass, rules[]}, suggestedBrandColor}` — دي اللي بتغذي المعاينة الحية
- `/admin/settings/identity/logo` · `/admin/settings/identity/favicon` (POST multipart) · `DELETE .../logo` (يرجع للـ wordmark)
- كل حفظ ناجح: صف `audit_logs` (`entity='store_identity'`) + إبطال كاش `settings:public` + revalidate للمتجر.
- `/admin/users` (CRUD staff) · `/admin/roles` (GET, PUT permissions)
- `/admin/audit-logs`
- `/admin/reports/sales|products|inventory?from=&to=` (+ `/export`)

## 3. Webhooks / Internal
- الـ API → storefront: `POST {STOREFRONT_URL}/internal/revalidate` مع secret لتحديث الكاش عند النشر. (ده Route Handler داخل تطبيق Next الخاص بالمتجر، **مش** جزء من الـ .NET API ولا من `/api/v1`.)
