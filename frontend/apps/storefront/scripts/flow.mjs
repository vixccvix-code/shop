// Walks the storefront the way a customer does and screenshots each step. Playwright drives the system
// Chrome rather than downloading a browser, so the flow runs anywhere Chrome is installed.
//
//   node scripts/flow.mjs http://localhost:3000 /downloads/ui-shots
import { chromium } from 'playwright-core';
import { mkdir } from 'node:fs/promises';
import { join } from 'node:path';

const base = process.argv[2] ?? 'http://localhost:3000';
const out = process.argv[3] ?? '/tmp/flow-shots';
const chrome = process.env.CHROME_PATH ?? '/usr/bin/google-chrome';

await mkdir(out, { recursive: true });

const browser = await chromium.launch({ executablePath: chrome, args: ['--no-sandbox'] });
const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
const step = async (name) => {
  await page.waitForTimeout(250);
  await page.screenshot({ path: join(out, `${name}.png`), fullPage: false });
  console.log(`shot: ${name}`);
};

// The product ids the flow needs, read from the public API the same way the shop does.
const products = await (await fetch(`${process.env.API_URL ?? 'http://localhost:5080'}/api/v1/products?pageSize=2`)).json();
const [first, second] = products.items;

// 1. A cart in localStorage, as if the shopper had added two things earlier.
await page.goto(`${base}/`);
await page.evaluate((items) => {
  window.localStorage.setItem('shop.cart.v1', JSON.stringify(items));
}, [
  { productId: first.id, slug: first.slug, name: first.name, imageUrl: first.imageUrl, qty: 1 },
  { productId: second.id, slug: second.slug, name: second.name, imageUrl: second.imageUrl, qty: 2 }
]);

// 2. The header's cart opens the drawer, and its total must be the server's sum rather than a zero.
await page.reload();
await page.getByRole('button', { name: 'السلة' }).first().click();
await page.waitForSelector('[data-testid="cart-total"]:not(:text("جارٍ"))', { timeout: 15000 });
await step('01-cart-drawer');

const drawerTotal = (await page.getByTestId('cart-total').innerText()).trim();
const validated = await (await fetch(`${process.env.API_URL ?? 'http://localhost:5080'}/api/v1/cart/validate`, {
  method: 'POST',
  headers: { 'content-type': 'application/json' },
  body: JSON.stringify([
    { productId: first.id, qty: 1 },
    { productId: second.id, qty: 2 }
  ])
})).json();
const expectedTotal = validated.lines.reduce((sum, line) => sum + line.lineTotal, 0);

// The drawer's number has to be the API's number, compared as digits rather than as a string with its
// bidi marks and Arabic-Indic numerals.
const digits = (text) =>
  Number(
    text
      .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
      .replace(/٫/g, '.')
      .replace(/[^\d.]/g, '')
  );

if (Math.abs(digits(drawerTotal) - expectedTotal) > 0.01) {
  throw new Error(`the drawer total ${drawerTotal} is not the API's ${expectedTotal.toFixed(2)}`);
}

console.log(`drawer total matches the API: ${drawerTotal}`);
await page.getByRole('button', { name: 'إغلاق ✕' }).click();

// 3. Checkout with a city and a coupon.
await page.goto(`${base}/checkout`);
await page.getByLabel('الاسم').fill('شهاب محمد');
await page.getByLabel('الموبايل').fill('01146606441');
await page.getByLabel('المدينة').fill('القاهرة');
await page.getByLabel('المنطقة (اختياري)').fill('مدينة نصر');
await page.getByLabel('العنوان').fill('١٢ شارع النيل');
await page.getByPlaceholder('كود الخصم').fill('WELCOME10');
await page.getByRole('button', { name: 'تطبيق' }).click();
await step('02-checkout-filled');

// 4. Place the order and land on the success state.
page.on('console', (message) => {
  if (message.type() === 'error') console.log(`console error: ${message.text()}`);
});
page.on('response', (response) => {
  if (response.url().includes('/api/v1/orders')) console.log(`orders response: ${response.status()}`);
});

await page.getByRole('button', { name: /تأكيد الطلب/ }).click();
try {
  await page.waitForSelector('text=تم استلام طلبك', { timeout: 12000 });
} catch (error) {
  await page.screenshot({ path: join(out, '03-order-failed.png') });
  console.log('order did not complete; see 03-order-failed.png');
  throw error;
}
await step('03-order-success');
const orderNumber = (await page.locator('p[dir="ltr"]').first().innerText()).trim();

// 5. Tracking with the right phone, then with a wrong one.
await page.goto(`${base}/track?orderNumber=${orderNumber}&phone=01146606441`);
await page.getByRole('button', { name: 'اعرض الطلب' }).click();
await page.waitForSelector(`text=${orderNumber}`, { timeout: 15000 });
await step('04-track-found');

await page.goto(`${base}/track`);
await page.getByLabel('رقم الطلب').fill(orderNumber);
await page.getByLabel('رقم الموبايل المستخدم في الطلب').fill('01000000000');
await page.getByRole('button', { name: 'اعرض الطلب' }).click();
await page.waitForSelector('text=لم نجد طلبًا', { timeout: 15000 });
await step('05-track-not-found');

// 6. The interactions that had been unverified: mega menu, autocomplete, the mobile filter sheet.
await page.goto(`${base}/`);
await page.getByRole('button', { name: /جميع الفئات/ }).click();
await step('06-mega-menu');

const search = page.getByPlaceholder('ابحث عن منتج أو قسم').first();
await search.fill('تي شيرت');
await page.waitForSelector('text=منتج', { timeout: 15000 });
await step('07-autocomplete');

// Measured rather than eyeballed: the list has to be as wide as the field it hangs from.
const widths = await page.evaluate(() => {
  const field = document.querySelector('input[name="q"]');
  const list = document.querySelector('ul.absolute');
  const rect = (el) => (el ? el.getBoundingClientRect().width : 0);
  return { field: rect(field), list: rect(list) };
});

console.log(`autocomplete widths: field ${Math.round(widths.field)}, list ${Math.round(widths.list)}`);

if (widths.list < widths.field - 8) {
  throw new Error(`the suggestion list is narrower than its field: ${widths.list} vs ${widths.field}`);
}

const mobile = await browser.newPage({ viewport: { width: 390, height: 844 } });
await mobile.goto(`${base}/c/${first.slug.split('-')[0] === '' ? 'sample-tshirts' : 'sample-tshirts'}`);
await mobile.getByRole('button', { name: 'تصفية' }).click();
await mobile.waitForTimeout(400);
await mobile.screenshot({ path: join(out, '08-mobile-filter-sheet.png') });
console.log('shot: 08-mobile-filter-sheet');

await browser.close();
console.log(`order placed: ${orderNumber}`);
