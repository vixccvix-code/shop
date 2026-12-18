'use client';

import { BarChart, ChartCard, DonutChart, InsightPanel, StatCard, Timeline, formatMoney } from '@shop/ui';
import { formatDate } from '@shop/ui';

export type Summary = {
  todayOrders: number;
  todayRevenue: number;
  ordersChangePercent: number | null;
  revenueChangePercent: number | null;
  pendingOrders: number;
  lowStockProducts: number;
  averageOrderValue: number;
};

export type SalesPoint = { label: string; value: number };
export type StatusSlice = { status: string; count: number };
export type TopProduct = { nameAr: string; quantity: number; revenue: number };
export type RecentOrder = { orderNumber: string; customerName: string; status: string; total: number; createdAt: string };
export type Insight = { code: string; title: string; detail: string | null; tone: string };

const STATUS_LABEL: Record<string, string> = {
  new: 'جديد',
  confirmed: 'مؤكد',
  processing: 'قيد التجهيز',
  out_for_delivery: 'في الطريق',
  delivered: 'تم التسليم',
  cancelled: 'ملغي',
  returned: 'مرتجع'
};

/** A fixed palette so the donut's colours do not change between renders. */
const STATUS_COLOR: Record<string, string> = {
  new: '#2563eb',
  confirmed: '#0891b2',
  processing: '#ca8a04',
  out_for_delivery: '#7c3aed',
  delivered: '#16a34a',
  cancelled: '#6b7280',
  returned: '#dc2626'
};

const RANGES = [
  { value: '7d', label: '٧ أيام' },
  { value: '30d', label: '٣٠ يوم' },
  { value: '90d', label: '٩٠ يوم' }
];

/**
 * T502: the dashboard. Every number on it comes from the API; nothing here computes a total, so the screen
 * and any report cannot disagree about what a day earned.
 */
export function DashboardScreen({
  summary,
  sales,
  statuses,
  topProducts,
  recentOrders,
  insights,
  range,
  onRange
}: {
  summary: Summary;
  sales: SalesPoint[];
  statuses: StatusSlice[];
  topProducts: TopProduct[];
  recentOrders: RecentOrder[];
  insights: Insight[];
  range: string;
  onRange: (range: string) => void;
}) {
  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold text-content-primary">لوحة التحكم</h1>
        <div className="flex gap-1 rounded-md border border-border p-1">
          {RANGES.map((option) => (
            <button
              key={option.value}
              type="button"
              onClick={() => onRange(option.value)}
              className={`rounded-sm px-2 py-1 text-xs ${range === option.value ? 'bg-brand-600 text-white' : 'text-content-secondary'}`}
            >
              {option.label}
            </button>
          ))}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="طلبات اليوم" value={String(summary.todayOrders)} change={summary.ordersChangePercent} hint="مقارنة بأمس" />
        <StatCard label="إيراد اليوم" value={formatMoney(summary.todayRevenue)} change={summary.revenueChangePercent} hint="مقارنة بأمس" />
        <StatCard label="طلبات محتاجة متابعة" value={String(summary.pendingOrders)} hint="جديد + مؤكد + قيد التجهيز" />
        <StatCard label="منتجات قاربت على النفاد" value={String(summary.lowStockProducts)} hint="عند الحد الأدنى أو أقل" />
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <ChartCard title={`المبيعات — ${RANGES.find((option) => option.value === range)?.label ?? ''}`} empty={sales.every((point) => point.value === 0)}>
          <BarChart points={sales} format={(value) => (value === 0 ? '' : String(Math.round(value)))} />
        </ChartCard>

        <ChartCard title="حالات الطلبات" empty={statuses.length === 0}>
          <DonutChart
            slices={statuses.map((slice) => ({
              label: STATUS_LABEL[slice.status] ?? slice.status,
              value: slice.count,
              color: STATUS_COLOR[slice.status] ?? '#94a3b8'
            }))}
            centerValue={String(statuses.reduce((sum, slice) => sum + slice.count, 0))}
            centerLabel="طلب"
          />
        </ChartCard>

        <ChartCard title="محتاج انتباهك">
          <div className="flex flex-col gap-2">
            {insights.map((insight) => (
              <InsightPanel
                key={insight.code}
                title={insight.title}
                detail={insight.detail ?? undefined}
                tone={(insight.tone as 'default' | 'success' | 'warning' | 'danger') ?? 'default'}
              />
            ))}
          </div>
        </ChartCard>
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
        <ChartCard title="الأكثر مبيعًا — آخر ٣٠ يوم" empty={topProducts.length === 0}>
          <ul className="flex flex-col gap-2 text-sm">
            {topProducts.map((product) => (
              <li key={product.nameAr} className="flex items-center gap-2">
                <span className="flex-1">{product.nameAr}</span>
                <span className="text-xs text-content-secondary">{product.quantity} قطعة</span>
                <span className="font-semibold">{formatMoney(product.revenue)}</span>
              </li>
            ))}
          </ul>
        </ChartCard>

        <ChartCard title="أحدث الطلبات" empty={recentOrders.length === 0}>
          <Timeline
            entries={recentOrders.map((order) => ({
              title: `${order.orderNumber} — ${order.customerName}`,
              detail: `${STATUS_LABEL[order.status] ?? order.status} · ${formatMoney(order.total)}`,
              time: formatDate(order.createdAt),
              tone: order.status === 'cancelled' || order.status === 'returned' ? 'danger' : order.status === 'delivered' ? 'success' : 'default'
            }))}
          />
        </ChartCard>
      </div>
    </div>
  );
}
