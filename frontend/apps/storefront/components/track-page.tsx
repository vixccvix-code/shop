'use client';

import { useEffect, useState } from 'react';
import { formatDateTime, formatMoney } from '@shop/ui';

const api = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';

type Tracked = {
  orderNumber: string;
  status: string;
  total: number;
  currency: string;
  createdAt: string;
  city: string;
  area: string | null;
  items: { nameAr: string; quantity: number; lineTotal: number }[];
  timeline: string[];
};

const STATUS_LABEL: Record<string, string> = {
  new: 'تم استلام الطلب',
  confirmed: 'تم التأكيد',
  processing: 'قيد التجهيز',
  out_for_delivery: 'في الطريق إليك',
  delivered: 'تم التسليم',
  cancelled: 'ملغي',
  returned: 'مرتجع'
};

export function TrackPage() {
  const [orderNumber, setOrderNumber] = useState('');
  const [phone, setPhone] = useState('');
  const [order, setOrder] = useState<Tracked | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  // A link from the success page carries both, so the lookup runs on arrival.
  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const number = params.get('orderNumber');
    const numberPhone = params.get('phone');

    if (number && numberPhone) {
      setOrderNumber(number);
      setPhone(numberPhone);
    }
  }, []);

  const lookup = async () => {
    setBusy(true);
    setError(null);
    setOrder(null);

    const response = await fetch(`${api}/api/v1/orders/track?orderNumber=${encodeURIComponent(orderNumber.trim())}&phone=${encodeURIComponent(phone.trim())}`).catch(() => null);
    setBusy(false);

    if (!response?.ok) {
      setError('order.not_found');
      return;
    }

    setOrder((await response.json()) as Tracked);
  };

  return (
    <main className="mx-auto flex max-w-2xl flex-col gap-4 px-4 py-6">
      <h1 className="text-xl font-bold text-content-primary">تتبع الطلب</h1>

      <div className="flex flex-col gap-3 rounded-lg border border-border bg-surface p-4">
        <label className="flex flex-col gap-1 text-xs text-content-secondary">
          رقم الطلب
          <input dir="ltr" value={orderNumber} onChange={(event) => setOrderNumber(event.target.value)} placeholder="ORD-2026-000123" className="rounded-md border border-border px-3 py-2 text-sm" />
        </label>
        <label className="flex flex-col gap-1 text-xs text-content-secondary">
          رقم الموبايل المستخدم في الطلب
          <input dir="ltr" value={phone} onChange={(event) => setPhone(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
        </label>
        <button type="button" onClick={lookup} disabled={busy} className="rounded-md bg-brand-600 px-4 py-2 text-sm font-semibold text-white disabled:bg-neutral-300">
          {busy ? 'جارٍ البحث…' : 'اعرض الطلب'}
        </button>
        {error ? <p className="text-sm text-danger-600">لم نجد طلبًا بهذه البيانات. تأكد من الرقم والموبايل.</p> : null}
      </div>

      {order ? (
        <div className="flex flex-col gap-3 rounded-lg border border-border bg-surface p-4">
          <div className="flex items-center justify-between">
            <span className="text-sm font-semibold text-content-primary" dir="ltr">{order.orderNumber}</span>
            <span className="rounded-sm bg-brand-50 px-2 py-0.5 text-xs text-brand-700">{STATUS_LABEL[order.status] ?? order.status}</span>
          </div>
          <p className="text-xs text-content-secondary" dir="ltr">{formatDateTime(order.createdAt)}</p>

          <ul className="flex flex-col gap-1 text-sm">
            {order.items.map((item) => (
              <li key={item.nameAr} className="flex justify-between">
                <span>{item.nameAr} × {item.quantity}</span>
                <span>{formatMoney(item.lineTotal)}</span>
              </li>
            ))}
          </ul>

          <div className="flex justify-between border-t border-border pt-2 text-sm font-bold text-danger-600">
            <span>الإجمالي</span>
            <span>{formatMoney(order.total)}</span>
          </div>

          <ol className="flex flex-col gap-1 text-xs text-content-secondary">
            {order.timeline.map((step, index) => (
              <li key={`${step}-${index}`}>{STATUS_LABEL[step] ?? step}</li>
            ))}
          </ol>
        </div>
      ) : null}
    </main>
  );
}
