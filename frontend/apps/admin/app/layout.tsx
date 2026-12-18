import type { Metadata } from 'next';
import { t } from '@shop/i18n';
import './globals.css';

export const metadata: Metadata = {
  title: t('auth.title'),
  // T010: the admin app must never be indexed.
  robots: { index: false, follow: false }
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="ar" dir="rtl">
      <body className="min-h-screen bg-page font-arabic text-content-primary">{children}</body>
    </html>
  );
}
