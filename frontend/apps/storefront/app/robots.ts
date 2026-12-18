import type { MetadataRoute } from 'next';

const baseUrl = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

/** T208: the storefront is indexable; the account, cart and wishlist pages are not. */
export default function robots(): MetadataRoute.Robots {
  return {
    rules: [
      {
        userAgent: '*',
        allow: '/',
        disallow: ['/cart', '/account', '/wishlist', '/search']
      }
    ],
    sitemap: `${baseUrl}/sitemap.xml`
  };
}
