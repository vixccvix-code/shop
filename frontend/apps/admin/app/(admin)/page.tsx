import { Card } from '@shop/ui';
import type { Insight, RecentOrder, SalesPoint, StatusSlice, Summary, TopProduct } from '@/components/dashboard-screen';
import { DashboardRange } from '@/components/dashboard-range';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

/** T502: the dashboard. Six reads, one screen. */
export default async function AdminHomePage({ searchParams }: { searchParams: Promise<{ range?: string }> }) {
  const { range = '7d' } = await searchParams;

  const [summary, sales, statuses, topProducts, recentOrders, insights] = await Promise.all([
    apiFetch<Summary>('/api/v1/admin/dashboard/summary'),
    apiFetch<SalesPoint[]>(`/api/v1/admin/dashboard/sales?range=${range}`),
    apiFetch<StatusSlice[]>('/api/v1/admin/dashboard/order-status'),
    apiFetch<TopProduct[]>('/api/v1/admin/dashboard/top-products'),
    apiFetch<RecentOrder[]>('/api/v1/admin/dashboard/recent-orders'),
    apiFetch<Insight[]>('/api/v1/admin/dashboard/insights')
  ]);

  if (summary === null) {
    return <Card className="p-6">تعذر تحميل لوحة التحكم.</Card>;
  }

  return (
    <DashboardRange
      range={range}
      summary={summary}
      sales={sales ?? []}
      statuses={statuses ?? []}
      topProducts={topProducts ?? []}
      recentOrders={recentOrders ?? []}
      insights={insights ?? []}
    />
  );
}
