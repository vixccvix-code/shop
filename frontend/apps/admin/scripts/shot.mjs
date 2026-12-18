// Signs into the admin the way a person does — no temporary route, no rebuild — and screenshots the
// routes it is given, following the first "تفاصيل" link when asked for an order detail.
//
//   node scripts/shot.mjs http://localhost:3001 <output-dir> orders orders/detail
//
// The API and the admin app have to be running, and the admin app has to be built with the API up: its
// pages fetch during the build, and a dead API turns a 40-second build into a two-minute one.
//
// The box this runs on has about 2 GB, so `--disable-dev-shm-usage` is not optional: without it Chrome is
// killed mid-navigation and the failure looks like a network error rather than a memory one.
import { chromium } from 'playwright-core';

const base = process.argv[2] ?? 'http://localhost:3001';
const out = process.argv[3] ?? '/downloads/ui-shots';
const routes = process.argv.slice(4);

const browser = await chromium.launch({
  executablePath: '/usr/bin/google-chrome',
  // The box has ~2 GB; without this Chrome is killed mid-navigation.
  args: ['--no-sandbox', '--disable-dev-shm-usage']
});

const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });

await page.goto(`${base}/login`, { waitUntil: 'commit', timeout: 20000 });
await page.waitForSelector('input[name="email"]', { timeout: 20000 });
await page.fill('input[name="email"]', 't104-admin@shop.local');
await page.fill('input[name="password"]', 'T104-Passw0rd!');
await page.click('button[type="submit"]');
await page.waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 25000 });
console.log('signed in');

for (const route of routes) {
  const name = route.replace(/[/?=&]+/g, '-').replace(/^-|-$/g, '');

  if (route === 'orders/detail') {
    await page.goto(`${base}/orders`, { waitUntil: 'commit', timeout: 20000 });
    await page.waitForSelector('text=تفاصيل', { timeout: 20000 });
    await page.getByRole('link', { name: 'تفاصيل' }).first().click();
    await page.waitForTimeout(2500);
  } else {
    await page.goto(`${base}/${route}`, { waitUntil: 'commit', timeout: 20000 });
    await page.waitForTimeout(2500);
  }

  await page.screenshot({ path: `${out}/admin-${name}.png` });
  console.log(`shot: admin-${name}.png at ${page.url()}`);
}

await browser.close();
