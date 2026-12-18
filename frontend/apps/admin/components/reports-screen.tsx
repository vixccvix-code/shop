'use client';

import { useState } from 'react';
import { Button, Card, DateField, formatMoney } from '@shop/ui';

export type SalesRow = { day: string; orders: number; revenue: number; discounts: number; shipping: number };
export type ProductRow = { sku: string; nameAr: string; sold: number; revenue: number; stockQty: number };
export type InventoryRow = { sku: string; nameAr: string; stockQty: number; lowStockThreshold: number; stockValue: number };

const KINDS = [
  { value: 'sales', label: 'المبيعات' },
  { value: 'products', label: 'المنتجات' },
  { value: 'inventory', label: 'المخزون' }
];

/** T503: the three reports, one tab each, with the range that produced them and an export beside it. */
export function ReportsScreen({
  kind,
  from,
  to,
  sales,
  products,
  inventory,
  onKind,
  onRange
}: {
  kind: string;
  from: string | null;
  to: string | null;
  sales: SalesRow[];
  products: ProductRow[];
  inventory: InventoryRow[];
  onKind: (kind: string) => void;
  onRange: (from: string | null, to: string | null) => void;
}) {
  const [fromValue, setFromValue] = useState<string | null>(from);
  const [toValue, setToValue] = useState<string | null>(to);

  const exportHref = `/api/admin/reports/${kind}/export${fromValue || toValue ? `?${new URLSearchParams({ ...(fromValue ? { from: fromValue } : {}), ...(toValue ? { to: toValue } : {}) })}` : ''}`;

  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold text-content-primary">التقارير</h1>
        <a href={exportHref} className="rounded-md bg-brand-600 px-3 py-1.5 text-xs font-semibold text-white">تصدير Excel</a>
      </div>

      <div className="flex gap-1 rounded-md border border-border p-1">
        {KINDS.map((option) => (
          <button
            key={option.value}
            type="button"
            onClick={() => onKind(option.value)}
            className={`rounded-sm px-3 py-1 text-xs ${kind === option.value ? 'bg-brand-600 text-white' : 'text-content-secondary'}`}
          >
            {option.label}
          </button>
        ))}
      </div>

      {kind !== 'inventory' ? (
        <Card className="flex flex-wrap items-end gap-3 p-4">
          <label className="flex w-40 flex-col gap-1 text-xs text-content-secondary">
            من
            <DateField value={fromValue} onChange={setFromValue} />
          </label>
          <label className="flex w-40 flex-col gap-1 text-xs text-content-secondary">
            إلى
            <DateField value={toValue} onChange={setToValue} />
          </label>
          <Button onClick={() => onRange(fromValue, toValue)}>تحديث</Button>
          <button
            type="button"
            onClick={() => {
              setFromValue(null);
              setToValue(null);
              onRange(null, null);
            }}
            className="text-xs text-content-secondary hover:text-brand-600"
          >
            آخر ٣٠ يوم
          </button>
        </Card>
      ) : null}

      <Card className="p-0">
        <table className="w-full text-sm">
          {kind === 'sales' ? (
            <>
              <thead className="border-b border-border text-content-secondary">
                <tr>
                  <th className="p-3 text-start">اليوم</th>
                  <th className="p-3 text-start">الطلبات</th>
                  <th className="p-3 text-start">الإيراد</th>
                  <th className="p-3 text-start">الخصومات</th>
                  <th className="p-3 text-start">الشحن</th>
                </tr>
              </thead>
              <tbody>
                {sales.length === 0 ? (
                  <tr><td colSpan={5} className="p-6 text-center text-content-muted">لا توجد مبيعات في هذه الفترة.</td></tr>
                ) : (
                  sales.map((row) => (
                    <tr key={row.day} className="border-b border-border last:border-0">
                      <td className="p-3" dir="ltr">{new Date(row.day).toLocaleDateString('en-GB')}</td>
                      <td className="p-3">{row.orders}</td>
                      <td className="p-3 font-semibold">{formatMoney(row.revenue)}</td>
                      <td className="p-3 text-content-secondary">{formatMoney(row.discounts)}</td>
                      <td className="p-3 text-content-secondary">{formatMoney(row.shipping)}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </>
          ) : kind === 'products' ? (
            <>
              <thead className="border-b border-border text-content-secondary">
                <tr>
                  <th className="p-3 text-start">المنتج</th>
                  <th className="p-3 text-start">SKU</th>
                  <th className="p-3 text-start">المباع</th>
                  <th className="p-3 text-start">الإيراد</th>
                  <th className="p-3 text-start">المخزون</th>
                </tr>
              </thead>
              <tbody>
                {products.length === 0 ? (
                  <tr><td colSpan={5} className="p-6 text-center text-content-muted">لا توجد مبيعات في هذه الفترة.</td></tr>
                ) : (
                  products.map((row) => (
                    <tr key={row.sku} className="border-b border-border last:border-0">
                      <td className="p-3">{row.nameAr}</td>
                      <td className="p-3 font-mono text-xs text-content-muted" dir="ltr">{row.sku}</td>
                      <td className="p-3">{row.sold}</td>
                      <td className="p-3 font-semibold">{formatMoney(row.revenue)}</td>
                      <td className="p-3 text-content-secondary">{row.stockQty}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </>
          ) : (
            <>
              <thead className="border-b border-border text-content-secondary">
                <tr>
                  <th className="p-3 text-start">المنتج</th>
                  <th className="p-3 text-start">SKU</th>
                  <th className="p-3 text-start">المخزون</th>
                  <th className="p-3 text-start">حد التنبيه</th>
                  <th className="p-3 text-start">قيمة المخزون</th>
                </tr>
              </thead>
              <tbody>
                {inventory.length === 0 ? (
                  <tr><td colSpan={5} className="p-6 text-center text-content-muted">لا توجد منتجات.</td></tr>
                ) : (
                  inventory.map((row) => (
                    <tr key={row.sku} className="border-b border-border last:border-0">
                      <td className="p-3">{row.nameAr}</td>
                      <td className="p-3 font-mono text-xs text-content-muted" dir="ltr">{row.sku}</td>
                      <td className={`p-3 ${row.stockQty <= row.lowStockThreshold ? 'font-semibold text-danger-600' : ''}`}>{row.stockQty}</td>
                      <td className="p-3 text-content-secondary">{row.lowStockThreshold}</td>
                      <td className="p-3 font-semibold">{formatMoney(row.stockValue)}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </>
          )}
        </table>
      </Card>

      <p className="text-xs text-content-muted">
        التقارير بتستثني الطلبات الملغية والمرتجعة من الإيراد، وقيمة المخزون بسعر البيع.
      </p>
    </div>
  );
}
