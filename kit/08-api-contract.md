# 08 — API Contract (REST)

- Base: `/api/v1`. JSON. أسماء الحقول camelCase. التواريخ ISO-8601 UTC.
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
| GET | `/settings/public` | اسم المتجر، لوجو، Theme، عملة، تواصل |
| POST | `/contact` | رسالة اتصل بنا |

مثال `GET /home`:
```json
{
  "sections": [
    { "id":"…","type":"hero_slider","title":null,
      "banners":[{ "id":"…","imageDesktopUrl":"…","imageMobileUrl":"…","title":"ابتسامة أكثر إشراقًا","buttonText":"تسوق الآن","badgeText":"بأسعار تبدأ من 21 ر.س","bgColor":"#F9CFE8","link":{"type":"category","target":"oral-care"} }] },
    { "id":"…","type":"product_carousel","title":"روتينك اليومي بأقل سعر","seeAllLink":"/plp/flash-sales",
      "products":[ /* ProductCard[] */ ] }
  ]
}
```

### المنتجات
| Method | Path | الوصف |
|--------|------|-------|
| GET | `/products` | قائمة + فلاتر: `categoryId/categorySlug, brandId, minPrice, maxPrice, onSale, inStock, tag, q, sort(newest\|price_asc\|price_desc\|discount\|best_selling), page, pageSize` — ترجع `facets` (براندات/نطاق سعر/عدّادات) |
| GET | `/products/{slug}` | تفاصيل منتج + صور + أقسام + مشابهة |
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
| GET | `/shipping/quote?city=&area=&subtotal=` | رسوم الشحن |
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
الـ Response `201`: `{ orderNumber, total, status }`.
أخطاء: `stock.insufficient` (يرجع الأصناف المتأثرة)، `coupon.invalid`, `shipping.unavailable`.
السيرفر **يعيد حساب كل الأسعار** ولا يثق بأي سعر من العميل، ويخصم المخزون داخل Transaction.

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
  "descriptionAr":"…","ingredientsAr":"…","usageAr":"…","warningsAr":"…",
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
| GET | `/admin/home/preview` (نفس شكل `/home` لكن يشمل الغير منشور) |

### Orders (`orders.read/manage`)
GET `/admin/orders` (status, from, to, q) · GET `/admin/orders/{id}` · POST `/admin/orders/{id}/status` `{toStatus, note}` · PATCH `/admin/orders/{id}/note` · GET `/admin/orders/{id}/invoice` (PDF) · GET `/admin/orders/export`
قواعد الانتقال: `new→confirmed→processing→out_for_delivery→delivered`، و`cancelled` من أي حالة قبل `delivered` (يرجّع المخزون)، و`returned` بعد `delivered` (اختياري إرجاع المخزون).
خصم المخزون عند **إنشاء الطلب** (حجز)، ويُرجَع عند الإلغاء.

### Others
- `/admin/customers` (GET, GET `/{id}`, PATCH `/{id}/block`)
- `/admin/coupons` (CRUD)
- `/admin/shipping-zones` (CRUD)
- `/admin/menus/{code}` (GET, PUT كامل الشجرة)
- `/admin/pages` (CRUD)
- `/admin/messages` (GET, PATCH read)
- `/admin/settings` (GET, PUT بالمفاتيح) · POST `/admin/settings/logo`
- `/admin/users` (CRUD staff) · `/admin/roles` (GET, PUT permissions)
- `/admin/audit-logs`
- `/admin/reports/sales|products|inventory?from=&to=` (+ `/export`)

## 3. Webhooks / Internal
- الـ API → storefront: `POST {STOREFRONT_URL}/api/revalidate` مع secret لتحديث الكاش عند النشر.
