import type { Metadata } from 'next';
import { buildThemeCss, fetchPublicIdentity, fontClassName, fontPreloadHref } from '@/lib/theme';
import './globals.css';

/**
 * T201: the storefront layout. 11 §5.1 wants the identity injected on the server before any stylesheet,
 * and 11 §5.6 wants the page to fall back to the build-time defaults rather than wait or go blank.
 */
export async function generateMetadata(): Promise<Metadata> {
  const identity = await fetchPublicIdentity();

  return {
    title: identity.storeName,
    description: identity.storeName,
    icons: identity.faviconUrl ?? identity.logoSquareUrl ?? undefined
  };
}

export default async function RootLayout({ children }: { children: React.ReactNode }) {
  const identity = await fetchPublicIdentity();

  return (
    <html lang="ar" dir="rtl" className={fontClassName(identity.fontFamily)}>
      <head>
        <style id="store-theme" dangerouslySetInnerHTML={{ __html: buildThemeCss(identity) }} />
        <link rel="preload" href={fontPreloadHref(identity.fontFamily)} as="font" type="font/woff2" crossOrigin="anonymous" />
      </head>
      <body className="min-h-screen bg-page font-arabic text-content-primary">{children}</body>
    </html>
  );
}
