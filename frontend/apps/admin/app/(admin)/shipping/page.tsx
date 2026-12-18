import { Card } from '@shop/ui';
import { ShippingScreen } from '@/components/shipping-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Zone = { id: string; city: string; area: string | null; fee: number; etaTextAr: string | null; etaTextEn: string | null; isActive: boolean };

/** T402: the shipping zones screen. */
export default async function ShippingPage() {
  const zones = await apiFetch<Zone[]>('/api/v1/admin/shipping-zones');

  if (zones === null) {
    return <Card className="p-6">تعذر تحميل مناطق الشحن.</Card>;
  }

  return <ShippingScreen zones={zones} />;
}
