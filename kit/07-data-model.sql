-- 07 — PostgreSQL schema (مرجعي؛ المصدر الفعلي هو EF Core Migrations)
-- يتطلب: PostgreSQL 14+

CREATE EXTENSION IF NOT EXISTS pgcrypto;   -- gen_random_uuid()
CREATE EXTENSION IF NOT EXISTS unaccent;
CREATE EXTENSION IF NOT EXISTS pg_trgm;

-- ============ تصنيف الجداول (قاعدة 6 في 01 §4) ============
-- كيان  (created_at + updated_at): users, roles, customer_profiles, brands, categories, products, tags,
--        banners, home_sections, menu_items, static_pages, store_settings, store_identity,
--        customer_addresses, shipping_zones, coupons, orders
-- ربط   (PK مركّب، بدون تواقيت): user_roles, role_permissions, product_categories, product_tags
-- تابع  (ملك الأب، بدون تواقيت): product_images, order_items
-- سجل   (append-only، created_at فقط): order_status_history, stock_movements, wishlists,
--        refresh_tokens, audit_logs
-- قاعدة 7: أي نص قابل للترجمة وبيظهر للعميل له توأم _en (nullable) جنب _ar الإجباري.

-- ============ Enums ============
CREATE TYPE order_status   AS ENUM ('new','confirmed','processing','out_for_delivery','delivered','cancelled','returned');
CREATE TYPE banner_placement AS ENUM ('hero','promo_row','campaign');
CREATE TYPE link_type      AS ENUM ('none','product','category','brand','page','url');
CREATE TYPE section_type   AS ENUM ('hero_slider','promo_banner_row','product_carousel','category_strip','brand_strip','campaign_banner','html');
CREATE TYPE product_source AS ENUM ('manual','category','brand','tag','newest','best_selling','discounted');
CREATE TYPE discount_type  AS ENUM ('percent','fixed');
CREATE TYPE stock_reason   AS ENUM ('order','order_cancel','manual','import','correction','return');
CREATE TYPE product_status AS ENUM ('draft','published');
CREATE TYPE banner_token   AS ENUM ('brand_soft','accent_soft','success_soft','warning_soft','danger_soft','neutral_soft','gradient_warm','gradient_cool');   -- BR-8: ألوان البانرات توكنز مش hex

-- ============ Functions ============
-- BR-6: تطبيع النص العربي (نفس الخوارزمية في C# ArabicNormalizer وبنفس الـ test vectors)
--   حذف التشكيل والتطويل | أ إ آ ٱ → ا | ة → ه | ى → ي | أرقام هندية → لاتينية | lowercase
CREATE OR REPLACE FUNCTION normalize_ar(t text) RETURNS text
LANGUAGE sql IMMUTABLE PARALLEL SAFE AS $$
  SELECT lower(
    translate(
      regexp_replace(coalesce(t, ''), '[\u064B-\u065F\u0670\u0640]', '', 'g'),
      'أإآٱةى٠١٢٣٤٥٦٧٨٩',
      'ااااهي0123456789'
    )
  )
$$;
-- مثال: normalize_ar('مُنتَجَات الأَطْفَال') = 'منتجات الاطفال' | normalize_ar('مدرسة') = 'مدرسه' | normalize_ar('مستشفى') = 'مستشفي'

-- ============ Identity (BR-7: مفاتيح uuid صريحة، أسماء snake_case) ============
-- في EF Core: IdentityUser<Guid> / IdentityRole<Guid> + ToTable("users"/"roles"/"user_roles") + UseSnakeCaseNamingConvention()
-- باقي جداول Identity (user_claims, user_logins, ...) تتولد بالـ Migrations بنفس الاتفاقية.
CREATE TABLE users (
  id                    uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  user_name             varchar(256) NOT NULL,
  normalized_user_name  varchar(256) NOT NULL UNIQUE,
  email                 varchar(256),
  normalized_email      varchar(256),
  email_confirmed       boolean NOT NULL DEFAULT false,
  phone_number          varchar(20),
  phone_number_confirmed boolean NOT NULL DEFAULT false,
  password_hash         text,
  security_stamp        text,
  concurrency_stamp     text,
  two_factor_enabled    boolean NOT NULL DEFAULT false,
  lockout_end           timestamptz,
  lockout_enabled       boolean NOT NULL DEFAULT true,
  access_failed_count   int NOT NULL DEFAULT 0,
  created_at            timestamptz NOT NULL DEFAULT now(),
  updated_at            timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE roles (
  id                uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  name              varchar(256) NOT NULL,
  normalized_name   varchar(256) NOT NULL UNIQUE,
  concurrency_stamp text,
  created_at        timestamptz NOT NULL DEFAULT now(),
  updated_at        timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE user_roles (
  user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  role_id uuid NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
  PRIMARY KEY (user_id, role_id)
);
CREATE TABLE refresh_tokens (
  id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id     uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  token_hash  text NOT NULL,
  expires_at  timestamptz NOT NULL,
  revoked_at  timestamptz,
  created_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_refresh_user ON refresh_tokens(user_id);

-- Profile للعميل:
CREATE TABLE customer_profiles (
  user_id      uuid PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE,
  full_name    varchar(150) NOT NULL,
  phone        varchar(20)  NOT NULL,
  is_blocked   boolean NOT NULL DEFAULT false,
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX ux_customer_phone ON customer_profiles(phone);

CREATE TABLE role_permissions (
  role_id     uuid NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
  permission  varchar(80) NOT NULL,              -- مثل products.write
  PRIMARY KEY (role_id, permission)
);

-- ============ Catalog ============
CREATE TABLE brands (
  id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  name_ar     varchar(150) NOT NULL,
  name_en     varchar(150),
  slug        varchar(160) NOT NULL UNIQUE,
  logo_url    text,
  is_active   boolean NOT NULL DEFAULT true,
  sort_order  int NOT NULL DEFAULT 0,
  is_deleted  boolean NOT NULL DEFAULT false,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE categories (
  id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  parent_id     uuid REFERENCES categories(id) ON DELETE RESTRICT,
  name_ar       varchar(150) NOT NULL,
  name_en       varchar(150),
  slug          varchar(160) NOT NULL UNIQUE,
  image_url     text,
  icon          varchar(60),
  sort_order    int NOT NULL DEFAULT 0,
  show_in_menu  boolean NOT NULL DEFAULT true,
  is_active     boolean NOT NULL DEFAULT true,
  seo_title     varchar(200),
  seo_description varchar(400),
  is_deleted    boolean NOT NULL DEFAULT false,
  created_at    timestamptz NOT NULL DEFAULT now(),
  updated_at    timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_categories_parent ON categories(parent_id, sort_order);

CREATE TABLE products (
  id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  sku             varchar(60)  NOT NULL UNIQUE,
  barcode         varchar(60),
  name_ar         varchar(250) NOT NULL,
  name_en         varchar(250),
  slug            varchar(280) NOT NULL UNIQUE,
  brand_id        uuid REFERENCES brands(id),
  short_desc_ar   varchar(500),
  short_desc_en   varchar(500),
  description_ar  text,
  description_en  text,
  specifications  jsonb NOT NULL DEFAULT '[]',                         -- [{"labelAr":"الخامة","valueAr":"قطن","labelEn":"Material","valueEn":"Cotton"}] → تاب «المواصفات»
  price           numeric(12,2) NOT NULL CHECK (price >= 0),          -- السعر الأساسي (قبل الخصم) بالجنيه EGP
  discount_type   discount_type,                                       -- null = بدون خصم
  discount_value  numeric(12,2) CHECK (discount_value >= 0),
  sale_price      numeric(12,2) NOT NULL CHECK (sale_price >= 0),      -- السعر النهائي المحسوب (يُحدَّث من الـ app عند الحفظ)
  discount_starts_at timestamptz,
  discount_ends_at   timestamptz,
  stock_qty       int NOT NULL DEFAULT 0 CHECK (stock_qty >= 0),       -- مخزون واحد
  low_stock_threshold int NOT NULL DEFAULT 5,
  status          product_status NOT NULL DEFAULT 'draft',
  is_featured     boolean NOT NULL DEFAULT false,
  sales_count     int NOT NULL DEFAULT 0,                              -- BR-4: يزيد عند أول delivered، وينقص عند returned
  -- (لا يوجد عمود للشحن والاسترجاع: تاب «الشحن والاسترجاع» يعرض static_pages بـ slug = shipping و returns)
  seo_title       varchar(200),
  seo_description varchar(400),
  search_text     text NOT NULL DEFAULT '',                            -- normalize_ar(name_ar || name_en || brand || sku) — BR-6
  is_deleted      boolean NOT NULL DEFAULT false,
  created_at      timestamptz NOT NULL DEFAULT now(),
  updated_at      timestamptz NOT NULL DEFAULT now()
  -- ملاحظة: concurrency token = xmin (يُعرَّف في EF Core)
);
CREATE INDEX ix_products_brand    ON products(brand_id);
CREATE INDEX ix_products_status   ON products(status) WHERE is_deleted = false;
CREATE INDEX ix_products_price    ON products(sale_price);
CREATE INDEX ix_products_search   ON products USING gin (search_text gin_trgm_ops);

CREATE TABLE product_categories (
  product_id  uuid NOT NULL REFERENCES products(id)   ON DELETE CASCADE,
  category_id uuid NOT NULL REFERENCES categories(id) ON DELETE CASCADE,
  is_primary  boolean NOT NULL DEFAULT false,
  PRIMARY KEY (product_id, category_id)
);
CREATE INDEX ix_pc_category ON product_categories(category_id);

CREATE TABLE product_images (
  id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  product_id  uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  url         text NOT NULL,
  thumb_url   text,
  alt_ar      varchar(250),
  alt_en      varchar(250),
  sort_order  int NOT NULL DEFAULT 0,
  is_main     boolean NOT NULL DEFAULT false
);
CREATE INDEX ix_pimg_product ON product_images(product_id, sort_order);

CREATE TABLE tags (                          -- وسوم: عرض اليوم، الأكثر مبيعًا، جديد ...
  id       uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  code     varchar(60) NOT NULL UNIQUE,      -- flash-sale, best-seller, new
  name_ar  varchar(100) NOT NULL,
  name_en  varchar(100),
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE product_tags (
  product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  tag_id     uuid NOT NULL REFERENCES tags(id)     ON DELETE CASCADE,
  PRIMARY KEY (product_id, tag_id)
);

CREATE TABLE stock_movements (
  id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  product_id  uuid NOT NULL REFERENCES products(id),
  delta       int  NOT NULL,                 -- موجب/سالب
  qty_after   int  NOT NULL,
  reason      stock_reason NOT NULL,
  ref_order_id uuid,                         -- FK لـ orders تُضاف بعد إنشاء orders (ALTER TABLE) أو من الـ Migration
  note        varchar(300),
  created_by  uuid REFERENCES users(id),
  created_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_stockmov_product ON stock_movements(product_id, created_at DESC);

-- ============ Storefront content ============
CREATE TABLE banners (
  id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  title_ar     varchar(200),
  title_en     varchar(200),
  subtitle_ar  varchar(300),
  subtitle_en  varchar(300),
  button_text_ar varchar(60),
  button_text_en varchar(60),
  image_desktop_url text NOT NULL,
  image_mobile_url  text,
  bg_token     banner_token NOT NULL DEFAULT 'brand_soft',   -- توكن مش hex (BR-8، 11 §8)
  badge_text_ar varchar(80),                 -- «خصم حتى 40%» / «بأسعار تبدأ من 99 ج.م»
  badge_text_en varchar(80),
  badge_token  banner_token NOT NULL DEFAULT 'danger_soft',
  placement    banner_placement NOT NULL,
  link_type    link_type NOT NULL DEFAULT 'none',
  link_target  varchar(500),                 -- id أو slug أو url حسب النوع
  sort_order   int NOT NULL DEFAULT 0,
  starts_at    timestamptz,
  ends_at      timestamptz,
  is_active    boolean NOT NULL DEFAULT true,
  is_deleted   boolean NOT NULL DEFAULT false,
  created_at   timestamptz NOT NULL DEFAULT now(),
  updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_banners_place ON banners(placement, sort_order) WHERE is_deleted = false;

CREATE TABLE home_sections (
  id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  type        section_type NOT NULL,
  title_ar    varchar(200),
  title_en    varchar(200),
  see_all_link varchar(500),
  config      jsonb NOT NULL DEFAULT '{}',   -- إعدادات حسب النوع (انظر الأسفل)
  sort_order  int NOT NULL DEFAULT 0,
  is_visible  boolean NOT NULL DEFAULT true,
  starts_at   timestamptz,
  ends_at     timestamptz,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_home_sections_order ON home_sections(sort_order);
-- أمثلة config:
--  hero_slider      : {"bannerIds":["..."], "autoplayMs":5000}
--  promo_banner_row : {"bannerIds":["..","..",".."]}
--  product_carousel : {"source":"tag","tagCode":"flash-sale","categoryId":null,"brandId":null,"productIds":[],"limit":12}
--  category_strip   : {"categoryIds":["..."]}
--  brand_strip      : {"brandIds":["..."]}
--  html             : {"html":"<p>...</p>"}

CREATE TABLE menu_items (                    -- قوائم الهيدر والفوتر
  id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  menu_code  varchar(30) NOT NULL,           -- header | footer_1 | footer_2
  parent_id  uuid REFERENCES menu_items(id) ON DELETE CASCADE,
  label_ar   varchar(120) NOT NULL,
  label_en   varchar(120),
  link_type  link_type NOT NULL DEFAULT 'url',
  link_target varchar(500),
  sort_order int NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE static_pages (
  id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  slug       varchar(120) NOT NULL UNIQUE,   -- about, shipping, returns, faq, privacy, terms
  title_ar   varchar(200) NOT NULL,
  title_en   varchar(200),
  content_ar text,
  content_en text,
  is_published boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE contact_messages (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  name varchar(150) NOT NULL, phone varchar(20), email varchar(200),
  message text NOT NULL, is_read boolean NOT NULL DEFAULT false,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE store_settings (                -- key/value
  key   varchar(80) PRIMARY KEY,
  value jsonb NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);
-- مفاتيح: store_name, logo_url, theme{brandPrimary,accent,radius}, contact{phone,email,whatsapp}, social{...},
--         free_shipping_threshold (رقم بالجنيه أو null — المكان الوحيد لحد الشحن المجاني، BR-3), default_seo, numbering_system
-- العملة مش هنا: ثابتة EGP في الكود (BR-1) وتتسجل في orders.currency.

-- هوية المتجر (BR-8، 11) — سطر واحد، قيود في الـ DB مش في الكود
CREATE TYPE store_font AS ENUM ('cairo','ibm_plex_sans_arabic','tajawal');

CREATE TABLE store_identity (
  id              smallint PRIMARY KEY DEFAULT 1 CHECK (id = 1),
  store_name_ar   varchar(80)  NOT NULL,
  store_name_en   varchar(80),
  logo_url        text,
  logo_square_url text,                       -- مولّد من اللوجو (قص مربع) → OG + فافيكون افتراضي
  favicon_url     text,
  brand_color     char(7)      NOT NULL DEFAULT '#1F57BE'
                               CHECK (brand_color ~ '^#[0-9A-Fa-f]{6}$'),
  font_family     store_font   NOT NULL DEFAULT 'cairo',
  created_at      timestamptz  NOT NULL DEFAULT now(),
  updated_at      timestamptz  NOT NULL DEFAULT now()
);
-- الـ seed بينشئ السطر ده بقيم 03 الافتراضية، فالمتجر شغال من أول migration.
-- اللون يُفحص تباين في الـ Application (R1…R5 في 11 §4.2) قبل الحفظ؛ الـ CHECK هنا للصيغة بس.

-- ============ Commerce ============
CREATE TABLE customer_addresses (
  id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id     uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  label       varchar(60),
  full_name   varchar(150) NOT NULL,
  phone       varchar(20)  NOT NULL,
  city        varchar(100) NOT NULL,
  area        varchar(100),
  address_line varchar(400) NOT NULL,
  is_default  boolean NOT NULL DEFAULT false,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_addr_user ON customer_addresses(user_id);

CREATE TABLE shipping_zones (
  id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  city          varchar(100) NOT NULL,
  area          varchar(100),
  fee           numeric(12,2) NOT NULL DEFAULT 0,          -- الحد المجاني مش هنا: store_settings.free_shipping_threshold (BR-3)
  eta_text_ar   varchar(100),
  eta_text_en   varchar(100),
  is_active     boolean NOT NULL DEFAULT true,
  created_at    timestamptz NOT NULL DEFAULT now(),
  updated_at    timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE coupons (
  id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  code          varchar(40) NOT NULL UNIQUE,
  type          discount_type NOT NULL,
  value         numeric(12,2) NOT NULL CHECK (value > 0),
  min_subtotal  numeric(12,2),
  max_discount  numeric(12,2),
  max_uses      int,
  used_count    int NOT NULL DEFAULT 0,
  starts_at     timestamptz,
  ends_at       timestamptz,
  is_active     boolean NOT NULL DEFAULT true,
  created_at    timestamptz NOT NULL DEFAULT now(),
  updated_at    timestamptz NOT NULL DEFAULT now()
);

CREATE SEQUENCE order_number_seq START 1;

CREATE TABLE orders (
  id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  order_number    varchar(30) NOT NULL UNIQUE,              -- ORD-2026-000123
  user_id         uuid REFERENCES users(id) ON DELETE SET NULL,   -- null = ضيف
  status          order_status NOT NULL DEFAULT 'new',
  currency        char(3) NOT NULL DEFAULT 'EGP',           -- BR-1: العملة وقت الإنشاء (ثابتة حاليًا EGP، ومسجّلة عشان أي تغيير مستقبلي ما يكسرش القديم)
  customer_name   varchar(150) NOT NULL,
  customer_phone  varchar(20)  NOT NULL,
  customer_email  varchar(200),
  city            varchar(100) NOT NULL,
  area            varchar(100),
  address_line    varchar(400) NOT NULL,
  notes           varchar(500),
  payment_method  varchar(20) NOT NULL DEFAULT 'cod',        -- cash on delivery فقط
  subtotal        numeric(12,2) NOT NULL,
  discount_total  numeric(12,2) NOT NULL DEFAULT 0,
  shipping_fee    numeric(12,2) NOT NULL DEFAULT 0,
  total           numeric(12,2) NOT NULL,                   -- نهائي وشامل أي ضريبة؛ مفيش سطر ضريبة في v1 (BR-9)
  coupon_id       uuid REFERENCES coupons(id),
  coupon_code     varchar(40),
  internal_note   text,
  created_at      timestamptz NOT NULL DEFAULT now(),
  updated_at      timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_orders_status  ON orders(status, created_at DESC);
CREATE INDEX ix_orders_phone   ON orders(customer_phone);
CREATE INDEX ix_orders_user    ON orders(user_id);

CREATE TABLE order_items (                   -- Snapshot وقت الشراء
  id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  order_id      uuid NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
  product_id    uuid NOT NULL REFERENCES products(id),
  sku           varchar(60)  NOT NULL,
  name_ar       varchar(250) NOT NULL,
  name_en       varchar(250),
  image_url     text,
  unit_price    numeric(12,2) NOT NULL,       -- السعر وقت الشراء (بعملة orders.currency)
  list_price    numeric(12,2) NOT NULL,       -- قبل الخصم
  quantity      int NOT NULL CHECK (quantity > 0),
  line_total    numeric(12,2) NOT NULL
);
CREATE INDEX ix_oi_order ON order_items(order_id);

CREATE TABLE order_status_history (
  id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  order_id   uuid NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
  from_status order_status,
  to_status   order_status NOT NULL,
  note       varchar(300),
  changed_by uuid REFERENCES users(id),
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE wishlists (
  user_id    uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  product_id uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  created_at timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (user_id, product_id)
);

-- ============ System ============
CREATE TABLE audit_logs (
  id          bigserial PRIMARY KEY,
  user_id     uuid REFERENCES users(id) ON DELETE SET NULL,
  action     varchar(60) NOT NULL,           -- create/update/delete/status_change
  entity      varchar(60) NOT NULL,
  entity_id   varchar(60),
  changes     jsonb,
  ip          varchar(60),
  created_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_audit_entity ON audit_logs(entity, entity_id);
