// The three self-hosted Arabic families live in @shop/ui (11 §5.4) and are served by the app from
// public/fonts, because a CSS url() inside a package is not rewritten by the app's bundler. One source,
// copied at build time, rather than two copies of 316KB that drift.
import { cp, mkdir } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const source = join(here, '../../../packages/ui/src/tokens/fonts');
const target = join(here, '../public/fonts');

await mkdir(target, { recursive: true });
await cp(source, target, { recursive: true });
console.log(`fonts synced to ${target}`);
