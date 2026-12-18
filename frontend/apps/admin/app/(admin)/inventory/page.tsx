import { Card } from '@shop/ui';
import { InventoryScreen, type InventoryRow } from '@/components/inventory-screen';
import { apiFetch, type Paged } from '@/lib/api';

export const dynamic = 'force-dynamic';

type SearchParams = Record<string, string | string[] | undefined>;

const read = (params: SearchParams, key: string) => {
  const value = params[key];
  return Array.isArray(value) ? value[0] : value;
};

/** 05 §4.7: the inventory list with its three tabs. */
export default async function InventoryPage({ searchParams }: { searchParams: Promise<SearchParams> }) {
  const params = await searchParams;
  const tab = read(params, 'tab') ?? 'all';
  const page = Number(read(params, 'page') ?? 1);

  const query = new URLSearchParams({ page: String(page), pageSize: '20' });
  if (tab === 'low') query.set('lowStockOnly', 'true');

  const data = await apiFetch<Paged<InventoryRow>>(`/api/v1/admin/inventory?${query.toString()}`);

  if (data === null) {
    return <Card className="p-6">تعذر تحميل المخزون.</Card>;
  }

  const rows = tab === 'out' ? data.items.filter((item) => item.stockQty === 0) : data.items;

  return <InventoryScreen rows={rows} total={data.total} tab={tab} page={page} pageSize={data.pageSize} />;
}
