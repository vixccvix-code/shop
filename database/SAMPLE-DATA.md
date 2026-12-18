# Sample data

The catalog you see on a fresh clone is sample data, not real products. It exists so the storefront and
the admin have something to show before the owner enters anything, and so a screenshot of an empty shop
does not look like a broken shop.

It is seeded by `SampleCatalogSeeder`, which runs once at startup and only when the products table is
empty. Every row it writes is marked:

- product SKUs start with `SAMPLE-`
- category, brand and product slugs start with `sample-`
- the images are `/uploads/seed/*.webp`, flat placeholders with the product's name on them

To remove it all, in one transaction:

```sql
BEGIN;
DELETE FROM home_sections      WHERE id::text LIKE '5a1f0000-%';
DELETE FROM banners            WHERE id::text LIKE '5a1f0000-%';
DELETE FROM product_categories WHERE product_id IN (SELECT id FROM products WHERE sku LIKE 'SAMPLE-%');
DELETE FROM product_images     WHERE product_id IN (SELECT id FROM products WHERE sku LIKE 'SAMPLE-%');
DELETE FROM product_tags       WHERE product_id IN (SELECT id FROM products WHERE sku LIKE 'SAMPLE-%');
DELETE FROM products           WHERE sku LIKE 'SAMPLE-%';
DELETE FROM categories         WHERE slug LIKE 'sample-%';
DELETE FROM brands             WHERE slug LIKE 'sample-%';
COMMIT;
```

It also seeds a homepage — two hero banners, a promo row and a best-selling carousel — with banner
images under `/uploads/seed/banners/`, so the storefront has something to show before the owner publishes
their own.

The sample rows are not test fixtures: the automated tests create and delete their own rows and do not
depend on these. Deleting the sample data cannot break a test.
