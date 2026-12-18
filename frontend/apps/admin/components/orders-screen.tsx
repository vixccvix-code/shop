'use client';

import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Badge, Button, Card, Input, Select, formatDateTime, formatMoney } from '@shop/ui';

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

const STATUSES = [
  { value: '', label: 'كل الحالات' },
  { value: 'new', label: 'جديد' },
  { value: 'confirmed', label: 'مؤكد' },
  { value: 'processing', label: 'قيد التجهيز' },
  { value: 'out_for_delivery', label: 'في الطريق' },
  { value: 'delivered', label: 'تم التسليم' },
  { value: 'cancelled', label: 'ملغي' },
  { value: 'returned', label: 'مرتجع' }
];

/** T406: the orders list, with the filters an admin actually uses to find one. */
export function OrdersScreen({ orders, status, query }: { orders: Order[]; status: string; query: string }) {
  const router = useRouter();
  const [term, setTerm] = useState(query);

  const apply = (nextStatus: string, nextQuery: string) => {
    const params = new URLSearchParams();

    if (nextStatus) params.set('status', nextStatus);
    if (nextQuery) params.set('q', nextQuery);

    router.push(`/orders${params.toString() ? `?${params}` : ''}`);
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">الطلبات</h1>

      <Card className="flex flex-wrap items-end gap-3 p-4">
        <label className="flex w-56 flex-col gap-1 text-xs text-content-secondary">
          الحالة
          <Select value={status} onValueChange={(value) => apply(value, term)} options={STATUSES} />
        </label>
        <label className="flex flex-1 flex-col gap-1 text-xs text-content-secondary">
          بحث برقم الطلب أو الموبايل أو الاسم
          <Input value={term} onChange={(event) => setTerm(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && apply(status, term)} />
        </label>
        <Button onClick={() => apply(status, term)}>بحث</Button>
      </Card>

      <Card className="p-0">
        <table className="w-full text-sm">
          <thead className="border-b border-border text-content-secondary">
            <tr>
              <th className="p-3 text-start">رقم الطلب</th>
              <th className="p-3 text-start">التاريخ</th>
              <th className="p-3 text-start">العميل</th>
              <th className="p-3 text-start">المدينة</th>
              <th className="p-3 text-start">القطع</th>
              <th className="p-3 text-start">الإجمالي</th>
              <th className="p-3 text-start">الحالة</th>
              <th className="p-3" />
            </tr>
          </thead>
          <tbody>
            {orders.length === 0 ? (
              <tr>
                <td colSpan={8} className="p-6 text-center text-content-muted">لا توجد طلبات مطابقة.</td>
              </tr>
            ) : (
              orders.map((order) => (
                <tr key={order.id} className="border-b border-border last:border-0">
                  <td className="p-3 font-mono text-xs" dir="ltr">{order.orderNumber}</td>
                  <td className="p-3 text-content-secondary" dir="ltr">{formatDateTime(order.createdAt)}</td>
                  <td className="p-3">
                    <span className="block">{order.customerName}</span>
                    <span className="block text-xs text-content-muted" dir="ltr">{order.customerPhone}</span>
                  </td>
                  <td className="p-3 text-content-secondary">{order.city}</td>
                  <td className="p-3 text-content-secondary">{order.itemCount}</td>
                  <td className="p-3 font-semibold">{formatMoney(order.total)}</td>
                  <td className="p-3">
                    <Badge variant={order.status === 'cancelled' || order.status === 'returned' ? 'neutral' : 'success'}>
                      {STATUSES.find((entry) => entry.value === order.status)?.label ?? order.status}
                    </Badge>
                  </td>
                  <td className="p-3">
                    <Link href={`/orders/${order.id}`} className="text-xs text-brand-600 hover:underline">تفاصيل</Link>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </Card>
    </div>
  );
}
