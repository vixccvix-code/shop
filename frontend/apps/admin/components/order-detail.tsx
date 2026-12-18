'use client';

import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Badge, Button, Card, CardTitle, formatDateTime, formatMoney } from '@shop/ui';

type Detail = {
  id: string;
  orderNumber: string;
  status: string;
  customerName: string;
  customerPhone: string;
  customerEmail: string | null;
  city: string;
  area: string | null;
  addressLine: string;
  notes: string | null;
  subtotal: number;
  discountTotal: number;
  shippingFee: number;
  total: number;
  currency: string;
  couponCode: string | null;
  createdAt: string;
  items: { productId: string; sku: string; nameAr: string; quantity: number; unitPrice: number; listPrice: number; lineTotal: number }[];
  history: { fromStatus: string | null; toStatus: string; note: string | null; createdAt: string }[];
};

const LABEL: Record<string, string> = {
  new: 'جديد',
  confirmed: 'مؤكد',
  processing: 'قيد التجهيز',
  out_for_delivery: 'في الطريق',
  delivered: 'تم التسليم',
  cancelled: 'ملغي',
  returned: 'مرتجع'
};

/** The moves the rules allow from each state — the API refuses anything else, and says why. */
const NEXT: Record<string, string[]> = {
  new: ['confirmed', 'cancelled'],
  confirmed: ['processing', 'cancelled'],
  processing: ['out_for_delivery', 'cancelled'],
  out_for_delivery: ['delivered', 'cancelled'],
  delivered: ['returned'],
  cancelled: [],
  returned: []
};

/** T406: one order, with its timeline and only the moves its current state allows. */
export function OrderDetail({ order }: { order: Detail }) {
  const router = useRouter();
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const move = async (status: string) => {
    setBusy(status);
    setError(null);

    const response = await fetch(`/api/admin/orders/${order.id}/status`, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ status, note: null })
    }).catch(() => null);

    setBusy(null);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'order.status_transition');
      return;
    }

    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-xl font-semibold text-content-primary" dir="ltr">{order.orderNumber}</h1>
          <p className="text-xs text-content-secondary" dir="ltr">{formatDateTime(order.createdAt)}</p>
        </div>
        <div className="flex items-center gap-2">
          <Badge variant={order.status === 'cancelled' || order.status === 'returned' ? 'neutral' : 'success'}>
            {LABEL[order.status] ?? order.status}
          </Badge>
          <a href={`/orders/${order.id}/print`} className="rounded-md border border-border px-3 py-1.5 text-xs text-content-secondary hover:text-brand-600">
            طباعة
          </a>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <Card className="p-4 lg:col-span-2">
          <CardTitle className="mb-3">القطع</CardTitle>
          <table className="w-full text-sm">
            <thead className="border-b border-border text-content-secondary">
              <tr>
                <th className="p-2 text-start">المنتج</th>
                <th className="p-2 text-start">SKU</th>
                <th className="p-2 text-start">الكمية</th>
                <th className="p-2 text-start">السعر</th>
                <th className="p-2 text-start">الإجمالي</th>
              </tr>
            </thead>
            <tbody>
              {order.items.map((item) => (
                <tr key={item.productId} className="border-b border-border last:border-0">
                  <td className="p-2">{item.nameAr}</td>
                  <td className="p-2 font-mono text-xs text-content-muted" dir="ltr">{item.sku}</td>
                  <td className="p-2">{item.quantity}</td>
                  <td className="p-2">{formatMoney(item.unitPrice)}</td>
                  <td className="p-2 font-semibold">{formatMoney(item.lineTotal)}</td>
                </tr>
              ))}
            </tbody>
          </table>

          <div className="mt-3 flex flex-col gap-1 border-t border-border pt-3 text-sm">
            <div className="flex justify-between text-content-secondary"><span>المنتجات</span><span>{formatMoney(order.subtotal)}</span></div>
            <div className="flex justify-between text-content-secondary"><span>الخصم{order.couponCode ? ` (${order.couponCode})` : ''}</span><span>{formatMoney(order.discountTotal)}</span></div>
            <div className="flex justify-between text-content-secondary"><span>الشحن</span><span>{formatMoney(order.shippingFee)}</span></div>
            <div className="flex justify-between text-base font-bold text-danger-600"><span>الإجمالي</span><span>{formatMoney(order.total)}</span></div>
          </div>
        </Card>

        <div className="flex flex-col gap-4">
          <Card className="p-4">
            <CardTitle className="mb-2">العميل</CardTitle>
            <p className="text-sm">{order.customerName}</p>
            <p className="text-sm text-content-secondary" dir="ltr">{order.customerPhone}</p>
            {order.customerEmail ? <p className="text-sm text-content-secondary" dir="ltr">{order.customerEmail}</p> : null}
            <p className="mt-2 text-sm text-content-secondary">{order.city}{order.area ? ` — ${order.area}` : ''}</p>
            <p className="text-sm text-content-secondary">{order.addressLine}</p>
            {order.notes ? <p className="mt-2 text-xs text-content-muted">ملاحظات: {order.notes}</p> : null}
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-2">تغيير الحالة</CardTitle>
            <div className="flex flex-wrap gap-2">
              {(NEXT[order.status] ?? []).length === 0 ? (
                <p className="text-xs text-content-muted">لا توجد خطوة تالية من هذه الحالة.</p>
              ) : (
                (NEXT[order.status] ?? []).map((next) => (
                  <Button key={next} size="sm" loading={busy === next} variant={next === 'cancelled' || next === 'returned' ? 'secondary' : 'primary'} onClick={() => move(next)}>
                    {LABEL[next]}
                  </Button>
                ))
              )}
            </div>
            {error ? <p className="mt-2 text-sm text-danger-600">{error}</p> : null}
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-2">السجل</CardTitle>
            <ol className="flex flex-col gap-2 text-xs text-content-secondary">
              {order.history.map((entry, index) => (
                <li key={`${entry.toStatus}-${index}`} className="flex flex-col">
                  <span>{entry.fromStatus ? `${LABEL[entry.fromStatus] ?? entry.fromStatus} ← ${LABEL[entry.toStatus] ?? entry.toStatus}` : LABEL[entry.toStatus] ?? entry.toStatus}</span>
                  <span className="text-content-muted" dir="ltr">{formatDateTime(entry.createdAt)}</span>
                </li>
              ))}
            </ol>
          </Card>
        </div>
      </div>
    </div>
  );
}
