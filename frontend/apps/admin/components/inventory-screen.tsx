'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, Drawer, Input } from '@shop/ui';

export type InventoryRow = {
  productId: string;
  sku: string;
  nameAr: string;
  stockQty: number;
  lowStockThreshold: number;
  isLow: boolean;
  status: string;
};

type Movement = {
  id: string;
  delta: number;
  qtyAfter: number;
  reason: string;
  note: string | null;
  createdAt: string;
};

const TABS = [
  { key: 'all', label: 'الكل' },
  { key: 'low', label: 'منخفض' },
  { key: 'out', label: 'نفد' }
] as const;

/** 05 §4.7: the light inventory table, its inline quantity and the movement drawer. */
export function InventoryScreen({
  rows,
  total,
  tab,
  page,
  pageSize
}: {
  rows: InventoryRow[];
  total: number;
  tab: string;
  page: number;
  pageSize: number;
}) {
  const router = useRouter();
  const [draft, setDraft] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);
  const [drawerProduct, setDrawerProduct] = useState<InventoryRow | null>(null);
  const [movements, setMovements] = useState<Movement[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const adjust = async (row: InventoryRow) => {
    const raw = draft[row.productId];
    if (raw === undefined || raw === '') return;

    const setTo = Number(raw);
    if (!Number.isFinite(setTo) || setTo < 0) return;

    setBusy(true);
    setError(null);
    const response = await fetch(`/api/admin/inventory/${row.productId}`, {
      method: 'PATCH',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ setTo, reason: 'manual', note: 'inline edit' })
    }).catch(() => null);
    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'stock.failed');
      return;
    }

    setDraft((current) => ({ ...current, [row.productId]: '' }));
    router.refresh();
  };

  const openLog = async (row: InventoryRow) => {
    setDrawerProduct(row);
    setMovements(null);

    const response = await fetch(`/api/admin/inventory/${row.productId}/movements`).catch(() => null);
    setMovements(response?.ok ? ((await response.json()) as Movement[]) : []);
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-xl font-semibold text-content-primary">المخزون</h1>
        <span className="text-sm text-content-secondary">{total} منتج</span>
      </div>

      <div className="flex items-center gap-2">
        {TABS.map((item) => (
          <Button
            key={item.key}
            size="sm"
            variant={tab === item.key ? 'primary' : 'ghost'}
            onClick={() => router.push(`/inventory?tab=${item.key}`)}
          >
            {item.label}
          </Button>
        ))}
      </div>

      {error ? <p className="text-sm text-danger-600">{error}</p> : null}

      <Card className="overflow-x-auto p-0">
        <table className="w-full text-right text-sm">
          <thead>
            <tr className="border-b border-border bg-page text-content-secondary">
              <th className="px-3 py-2 font-medium">المنتج</th>
              <th className="px-3 py-2 font-medium">SKU</th>
              <th className="px-3 py-2 font-medium">الكمية</th>
              <th className="px-3 py-2 font-medium">الحد الأدنى</th>
              <th className="px-3 py-2 font-medium">الحالة</th>
              <th className="px-3 py-2" />
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.productId} className="border-b border-border last:border-0">
                <td className="px-3 py-2 text-content-primary">{row.nameAr}</td>
                <td className="px-3 py-2 text-content-secondary" dir="ltr">
                  {row.sku}
                </td>
                <td className="px-3 py-2">
                  <Input
                    dir="ltr"
                    inputMode="numeric"
                    aria-label={`كمية ${row.nameAr}`}
                    className={row.isLow ? 'h-8 w-[5rem] border-danger-600' : 'h-8 w-[5rem]'}
                    value={draft[row.productId] ?? String(row.stockQty)}
                    disabled={busy}
                    onChange={(event) => setDraft({ ...draft, [row.productId]: event.target.value })}
                    onBlur={() => adjust(row)}
                  />
                </td>
                <td className="px-3 py-2 text-content-secondary">{row.lowStockThreshold}</td>
                <td className="px-3 py-2">
                  {row.stockQty === 0 ? (
                    <Badge variant="danger">نفد</Badge>
                  ) : row.isLow ? (
                    <Badge variant="warning">منخفض</Badge>
                  ) : (
                    <Badge variant="success">متوفر</Badge>
                  )}
                </td>
                <td className="px-3 py-2">
                  <Button size="sm" variant="ghost" onClick={() => openLog(row)}>
                    سجل الحركة
                  </Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>

        {rows.length === 0 ? <p className="p-6 text-center text-sm text-content-muted">لا منتجات في هذا التبويب.</p> : null}
      </Card>

      <div className="flex items-center justify-between text-sm text-content-secondary">
        <span>
          صفحة {page} من {Math.max(1, Math.ceil(total / pageSize))}
        </span>
        <span className="flex items-center gap-2">
          <Button size="sm" variant="outline" disabled={page <= 1} onClick={() => router.push(`/inventory?tab=${tab}&page=${page - 1}`)}>
            السابق
          </Button>
          <Button
            size="sm"
            variant="outline"
            disabled={page >= Math.ceil(total / pageSize)}
            onClick={() => router.push(`/inventory?tab=${tab}&page=${page + 1}`)}
          >
            التالي
          </Button>
        </span>
      </div>

      <Drawer
        open={drawerProduct !== null}
        onOpenChange={(open) => {
          if (!open) setDrawerProduct(null);
        }}
        title={drawerProduct ? `سجل حركة ${drawerProduct.nameAr}` : 'سجل الحركة'}
      >
        {movements === null ? (
          <p className="text-sm text-content-muted">جارٍ التحميل…</p>
        ) : movements.length === 0 ? (
          <p className="text-sm text-content-muted">لا حركات مسجلة بعد.</p>
        ) : (
          <ol className="relative flex flex-col gap-4 border-s border-border ps-4">
            {movements.map((movement) => (
              <li key={movement.id} className="relative">
                <span className="absolute -start-[21px] top-1 h-2 w-2 rounded-full bg-brand-600" aria-hidden="true" />
                <p className="text-sm text-content-primary">
                  <span dir="ltr" className={movement.delta >= 0 ? 'text-success-600' : 'text-danger-600'}>
                    {movement.delta >= 0 ? `+${movement.delta}` : movement.delta}
                  </span>{' '}
                  → {movement.qtyAfter}
                </p>
                <p className="text-xs text-content-muted">
                  {movement.reason}
                  {movement.note ? ` · ${movement.note}` : ''} · {new Date(movement.createdAt).toLocaleString('ar-EG')}
                </p>
              </li>
            ))}
          </ol>
        )}
      </Drawer>
    </div>
  );
}
