import type { Metadata } from 'next';
import { buildThemeCss, fetchPublicIdentity, fontClassName, fontPreloadHref } from '@/lib/theme';
import { fetchCategoryTree } from '@/lib/catalog';
import { BottomNav } from '@/components/bottom-nav';
import { SiteFooter } from '@/components/site-footer';
import { SiteHeader } from '@/components/site-header';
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
  const [identity, categories] = await Promise.all([fetchPublicIdentity(), fetchCategoryTree()]);

  return (
    <html lang="ar" dir="rtl" className={fontClassName(identity.fontFamily)}>
      <head>
        <style id="store-theme" dangerouslySetInnerHTML={{ __html: buildThemeCss(identity) }} />
        <link rel="preload" href={fontPreloadHref(identity.fontFamily)} as="font" type="font/woff2" crossOrigin="anonymous" />
      </head>
      <body className="flex min-h-screen flex-col bg-page font-arabic text-content-primary">
        <SiteHeader identity={identity} categories={categories} />
        <div className="flex-1 pb-16 md:pb-0">{children}</div>
        <SiteFooter identity={identity} categories={categories} />
        <BottomNav />
      </body>
    </html>
  );
}
