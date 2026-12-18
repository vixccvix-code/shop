import { Card } from '@shop/ui';
import { fetchPublicIdentity } from '@/lib/theme';
import { organizationJsonLd } from '@/lib/structured-data';

export default async function HomePage() {
  const identity = await fetchPublicIdentity();

  const baseUrl = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

  return (
    <main className="mx-auto flex min-h-screen max-w-5xl flex-col gap-4 p-6">
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{ __html: JSON.stringify(organizationJsonLd(identity.storeName, baseUrl, identity.logoUrl)) }}
      />
      <header className="flex items-center justify-between">
        <h1 className="text-xl font-semibold text-content-primary">{identity.storeName}</h1>
        <span className="text-sm text-content-secondary">المتجر قيد البناء</span>
      </header>

      <Card className="p-6">
        <p className="text-content-primary">
          هيكل المتجر جاهز: الاتجاه RTL، الخط المختار، وألوان الهوية تُحقن من السيرفر قبل أول رسم.
        </p>
        <p className="mt-2 text-sm text-content-secondary">الصفحة الرئيسية الديناميكية تأتي في المرحلة الثالثة.</p>
      </Card>
    </main>
  );
}
