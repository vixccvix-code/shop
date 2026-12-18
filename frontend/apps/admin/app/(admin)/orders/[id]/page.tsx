import { Card } from '@shop/ui';
import { OrderDetail } from '@/components/order-detail';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

/** T406: one order. */
export default async function OrderPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const order = await apiFetch<React.ComponentProps<typeof OrderDetail>['order']>(`/api/v1/admin/orders/${id}`);

  if (order === null) {
    return <Card className="p-6">تعذر تحميل الطلب.</Card>;
  }

  return <OrderDetail order={order} />;
}
