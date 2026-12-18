import type { Metadata } from 'next';
import { t } from '@shop/i18n';
import { buildThemeCss, fetchPublicIdentity, fontClassName, fontPreloadHref } from '@/lib/theme';
import './globals.css';

export async function generateMetadata(): Promise<Metadata> {
  const identity = await fetchPublicIdentity();

  return {
    title: identity.storeName || t('auth.title'),
    // T010: the admin app must never be indexed.
    robots: { index: false, follow: false },
    icons: identity.faviconUrl ?? identity.logoSquareUrl ?? undefined
  };
}

/**
 * 11 §5.1 and §5.7: the identity is read on the server and written into the head before any stylesheet,
 * so the first paint already carries the store's colour and font. The admin gets the same treatment as
 * the storefront, which is what keeps the two apps the same colour.
 */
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
