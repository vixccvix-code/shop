import { Card } from '@shop/ui';
import { IdentityScreen } from '@/components/identity-screen';
import { apiFetch, apiPost } from '@/lib/api';

export const dynamic = 'force-dynamic';

type AdminSettings = {
  identity: {
    storeNameAr: string;
    storeNameEn: string | null;
    logoUrl: string | null;
    logoSquareUrl: string | null;
    faviconUrl: string | null;
    brandColor: string;
    brandScale: Record<string, string>;
    fontFamily: string;
    updatedAt: string;
  };
};

/** 05 §4.9: the identity screen, reading through the server helper and writing through the proxy. */
export default async function IdentitySettingsPage() {
  const settings = await apiFetch<AdminSettings>('/api/v1/admin/settings');

  if (settings === null) {
    return <Card className="p-6">تعذر تحميل إعدادات الهوية.</Card>;
  }

  // The contrast meter is part of the first paint, so the report is computed on the server rather than
  // arriving after a client round trip.
  const preview = await apiPost<{
    contrast: { pass: boolean; rules: unknown[]; suggestedBrandColor: string | null };
    brandScale: Record<string, string>;
  }>('/api/v1/admin/settings/identity/preview', {
    brandColor: settings.identity.brandColor,
    fontFamily: settings.identity.fontFamily
  });

  return <IdentityScreen identity={settings.identity} initialPreview={preview as never} />;
}
