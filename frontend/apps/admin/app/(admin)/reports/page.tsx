import { Card } from '@shop/ui';
import type { InventoryRow, ProductRow, SalesRow } from '@/components/reports-screen';
import { ReportsRange } from '@/components/reports-range';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

/** T503: the reports. One screen, three reads, and the export beside them. */
export default async function ReportsPage({ searchParams }: { searchParams: Promise<{ kind?: string; from?: string; to?: string }> }) {
  const { kind = 'sales', from, to } = await searchParams;
  const range = new URLSearchParams({ ...(from ? { from } : {}), ...(to ? { to } : {}) }).toString();

  const sales = kind === 'sales' ? await apiFetch<SalesRow[]>(`/api/v1/admin/reports/sales${range ? `?${range}` : ''}`) : [];
  const products = kind === 'products' ? await apiFetch<ProductRow[]>(`/api/v1/admin/reports/products${range ? `?${range}` : ''}`) : [];
  const inventory = kind === 'inventory' ? await apiFetch<InventoryRow[]>('/api/v1/admin/reports/inventory') : [];

  if (sales === null || products === null || inventory === null) {
    return <Card className="p-6">تعذر تحميل التقرير.</Card>;
  }

  return (
    <ReportsRange kind={kind} from={from ?? null} to={to ?? null} sales={sales} products={products} inventory={inventory} />
  );
}
