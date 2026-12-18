import { Card } from '@shop/ui';
import { OrdersScreen } from '@/components/orders-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Order = {
  id: string;
  orderNumber: string;
  status: string;
  customerName: string;
  customerPhone: string;
  city: string;
  total: number;
  currency: string;
  itemCount: number;
  createdAt: string;
};

/** T406: the orders list. */
export default async function OrdersPage({ searchParams }: { searchParams: Promise<{ status?: string; q?: string }> }) {
  const { status = '', q = '' } = await searchParams;
  const params = new URLSearchParams();

  if (status) params.set('status', status);
  if (q) params.set('q', q);

  const orders = await apiFetch<Order[]>(`/api/v1/admin/orders${params.toString() ? `?${params}` : ''}`);

  if (orders === null) {
    return <Card className="p-6">تعذر تحميل الطلبات.</Card>;
  }

  return <OrdersScreen orders={orders} status={status} query={q} />;
}
