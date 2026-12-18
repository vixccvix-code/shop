// T602: the three end-to-end scenarios, run against the real API, storefront and admin. Playwright drives the
// system Chrome, so nothing downloads a browser.
//
//   node e2e/run.mjs            (expects all three apps already running)
//
// Each scenario asserts; a failed assertion exits non-zero, so this is a stage in scripts/test.sh rather than
// a script someone remembers to run.
import { createRequire } from 'node:module';

// Resolved from the storefront app, which is where the workspace installs playwright-core: a bare import here
// would look in this folder's own node_modules and find nothing.
const require = createRequire(new URL('../frontend/apps/storefront/package.json', import.meta.url));
const { chromium } = require('playwright-core');

const api = process.env.API_URL ?? 'http://localhost:5080';
const store = process.env.STOREFRONT_URL ?? 'http://localhost:3000';
const admin = process.env.ADMIN_URL ?? 'http://localhost:3001';
const chrome = process.env.CHROME_PATH ?? '/usr/bin/google-chrome';
const adminEmail = process.env.ADMIN_EMAIL ?? 't104-admin@shop.local';
const adminPassword = process.env.ADMIN_PASSWORD ?? 'T104-Passw0rd!';

let failures = 0;

// A revalidation the storefront refuses looks exactly like a change that never reached it, so the secret is
// checked before the scenarios run rather than leaving the failure to be guessed at from a stale page.
const revalidateSecret = process.env.REVALIDATE_SECRET ?? 'devsecret';

const probe = await fetch(`${store}/internal/revalidate`, {
  method: 'POST',
  headers: { 'content-type': 'application/json' },
  body: JSON.stringify({ tags: ['e2e-probe'], secret: revalidateSecret })
});

if (!probe.ok) {
  console.error(`e2e: the storefront refused the revalidation probe (${probe.status}); is REVALIDATE_SECRET set on both the API and the storefront?`);
  process.exit(1);
}

const adminToken = async () => {
  const response = await fetch(`${api}/api/v1/auth/login`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ email: adminEmail, password: adminPassword })
  });

  return response.ok ? (await response.json()).accessToken : null;
};

const check = (condition, message) => {
  if (condition) {
    console.log(`  ok   ${message}`);
    return;
  }

  failures += 1;
  console.log(`  FAIL ${message}`);
};

const browser = await chromium.launch({ executablePath: chrome, args: ['--no-sandbox', '--disable-dev-shm-usage'] });

try {
  // 1. Browse, cart, order — the whole customer path, ending on a real order number.
  {
    console.log('scenario 1: browse → cart → order');
    const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });

    const listing = await (await fetch(`${api}/api/v1/products?pageSize=1&inStock=true`)).json();
    const product = listing.items[0];
    check(Boolean(product), 'the store has at least one product in stock');

    await page.goto(`${store}/`, { waitUntil: 'domcontentloaded' });
    await page.evaluate((item) => {
      window.localStorage.setItem('shop.cart.v1', JSON.stringify([
        { productId: item.id, slug: item.slug, name: item.name, imageUrl: item.imageUrl, qty: 1 }
      ]));
    }, product);

    await page.goto(`${store}/checkout`, { waitUntil: 'domcontentloaded' });
    await page.waitForTimeout(800);

    // The labels are the ones the checkout renders, the same ones the customer flow uses.
    const phone = `011${String(Date.now()).slice(-8)}`;
    await page.getByLabel('الاسم').fill('عميل الاختبار');
    await page.getByLabel('الموبايل').fill(phone);
    await page.getByLabel('المدينة').fill('القاهرة');
    await page.getByLabel('المنطقة (اختياري)').fill('مدينة نصر');
    await page.getByLabel('العنوان').fill('١٢ شارع الاختبار');

    await page.getByRole('button', { name: /تأكيد الطلب/ }).click();

    let placed = true;
    try {
      await page.waitForSelector('text=تم استلام طلبك', { timeout: 15000 });
    } catch {
      placed = false;
    }

    check(placed, 'the checkout reached its success state');

    const body = await page.locator('body').innerText();
    const orderNumber = body.match(/ORD-\d{4}-\d{6}/)?.[0];
    check(Boolean(orderNumber), `the order was placed and its number shown (${orderNumber ?? 'none'})`);

    await page.close();
  }

  // 2. An admin adds a product and it appears in the store — the round trip that proves the cache is not lying.
  {
    console.log('scenario 2: admin adds a product, the store shows it');
    const page = await browser.newPage({ viewport: { width: 1360, height: 900 } });

    await page.goto(`${admin}/login`, { waitUntil: 'domcontentloaded' });
    await page.locator('input[type="email"], input[name="email"]').first().fill(adminEmail);
    await page.locator('input[type="password"]').first().fill(adminPassword);
    await page.getByRole('button', { name: /دخول|تسجيل/ }).first().click();
    await page.waitForURL((url) => !url.pathname.includes('/login'), { timeout: 20000 });

    const marker = `E2E ${Date.now()}`;
    const slug = `e2e-${Date.now()}`;

    // Created through the API with the session the browser holds, then read back from the storefront.
    // The admin's session lives in an httpOnly cookie, so the token comes from the API itself with the same
    // credentials the browser just used. The browser's own sign-in above is the proof the admin app accepts them.
    const token = await adminToken();
    check(Boolean(token), 'the admin signed in and holds a token');

    const category = await (await fetch(`${api}/api/v1/categories/tree`)).json();
    const categoryId = category[0]?.children?.[0]?.id ?? category[0]?.id;

    const created = await fetch(`${api}/api/v1/admin/products`, {
      method: 'POST',
      headers: { 'content-type': 'application/json', authorization: `Bearer ${token}` },
      body: JSON.stringify({
        sku: slug.toUpperCase(),
        slug,
        nameAr: marker,
        price: 250,
        discount: null,
        stockQty: 5,
        lowStockThreshold: 2,
        status: 'published',
        categoryIds: [categoryId],
        primaryCategoryId: null,
        tagIds: [],
        specifications: []
      })
    });

    check(created.ok, `the product was created (${created.status})`);

    // The admin's own products screen has to show it too, not only the API.
    await page.goto(`${admin}/products`, { waitUntil: 'domcontentloaded' });
    await page.waitForTimeout(800);
    check((await page.locator('body').innerText()).includes(marker), 'the admin product list shows the new product');

    const storePage = await browser.newPage({ viewport: { width: 1280, height: 900 } });
    await storePage.goto(`${store}/p/${slug}`, { waitUntil: 'domcontentloaded' });
    await storePage.waitForTimeout(600);
    const storeBody = await storePage.locator('body').innerText();
    check(storeBody.includes(marker), 'the store shows the product the admin just created');

    await created.json().then((body) => fetch(`${api}/api/v1/admin/products/${body.id}`, { method: 'DELETE', headers: { authorization: `Bearer ${token}` } })).catch(() => null);

    await page.close();
    await storePage.close();
  }

  // 3. A banner change reaches the storefront rather than waiting for a cache window.
  {
    console.log('scenario 3: a banner change reaches the store');
    const page = await browser.newPage({ viewport: { width: 1360, height: 900 } });

    await page.goto(`${admin}/login`, { waitUntil: 'domcontentloaded' });
    await page.locator('input[type="email"], input[name="email"]').first().fill(adminEmail);
    await page.locator('input[type="password"]').first().fill(adminPassword);
    await page.getByRole('button', { name: /دخول|تسجيل/ }).first().click();
    await page.waitForURL((url) => !url.pathname.includes('/login'), { timeout: 20000 });

    const token = await adminToken();
    const before = await (await fetch(`${store}/`, { headers: { 'cache-control': 'no-cache' } })).text();

    // A banner's title is what the hero actually renders, so that is what the change has to reach. Editing a
    // section's own title would pass whether or not the storefront ever showed it.
    const bannersResponse = await fetch(`${api}/api/v1/admin/banners`, { headers: { authorization: `Bearer ${token}` } });
    const banners = bannersResponse.ok ? await bannersResponse.json() : [];
    const banner = Array.isArray(banners) ? banners[0] : null;

    check(Boolean(banner), 'the shop has a banner to change');

    const marker = `بانر الاختبار ${Date.now()}`;

    if (banner) {
      const original = banner.banner.titleAr;
      const response = await fetch(`${api}/api/v1/admin/banners/${banner.id}`, {
        method: 'PUT',
        headers: { 'content-type': 'application/json', authorization: `Bearer ${token}` },
        body: JSON.stringify({ ...banner.banner, titleAr: marker })
      });

      check(response.ok, `the banner was updated (${response.status})`);

      // The revalidate the save asks for, plus the moment it takes the storefront to rebuild the page.
      await page.waitForTimeout(2500);
      const after = await (await fetch(`${store}/`, { headers: { 'cache-control': 'no-cache' } })).text();

      check(after.includes(marker), 'the storefront shows the new banner text after the change');

      // Put it back, so a run does not leave the shop's homepage saying "test banner".
      await fetch(`${api}/api/v1/admin/banners/${banner.id}`, {
        method: 'PUT',
        headers: { 'content-type': 'application/json', authorization: `Bearer ${token}` },
        body: JSON.stringify({ ...banner.banner, titleAr: original })
      });

      check(before.includes(original), 'the banner was the one the storefront was showing');
    }

    await page.close();
  }
} finally {
  await browser.close();
}

console.log(failures === 0 ? 'e2e: all scenarios passed' : `e2e: ${failures} assertion(s) failed`);
process.exit(failures === 0 ? 0 : 1);
