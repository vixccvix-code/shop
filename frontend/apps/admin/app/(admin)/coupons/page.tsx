import { Card } from '@shop/ui';
import { CouponsScreen } from '@/components/coupons-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Coupon = {
  id: string;
  code: string;
  type: string;
  value: number;
  minSubtotal: number | null;
  maxDiscount: number | null;
  maxUses: number | null;
  usedCount: number;
  startsAt: string | null;
  endsAt: string | null;
  isActive: boolean;
};

/** T403: the coupons screen. */
export default async function CouponsPage() {
  const coupons = await apiFetch<Coupon[]>('/api/v1/admin/coupons');

  if (coupons === null) {
    return <Card className="p-6">تعذر تحميل الكوبونات.</Card>;
  }

  return <CouponsScreen coupons={coupons} />;
}
