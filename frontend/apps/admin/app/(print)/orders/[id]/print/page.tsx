import { notFound } from 'next/navigation';
import { formatDateTime, formatMoney } from '@shop/ui';
import { apiFetch } from '@/lib/api';
import { PrintButton } from '@/components/print-button';

export const dynamic = 'force-dynamic';
export const metadata = { title: 'طلب للطباعة', robots: { index: false, follow: false } };

type Detail = {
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
  items: { sku: string; nameAr: string; quantity: number; unitPrice: number; lineTotal: number }[];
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

/**
 * T406: the printable order — the number, the items, the money broken out, the customer, the address and the
 * date, and nothing else. Print styles drop the button and any colour that would cost ink.
 */
export default async function PrintOrderPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const order = await apiFetch<Detail>(`/api/v1/admin/orders/${id}`);

  if (order === null) {
    notFound();
  }

  return (
    <main className="mx-auto max-w-3xl p-8 print:p-0">
      <div className="mb-6 flex items-start justify-between print:mb-4">
        <div>
          <h1 className="text-2xl font-bold" dir="ltr">{order.orderNumber}</h1>
          <p className="text-sm text-neutral-600" dir="ltr">{formatDateTime(order.createdAt)}</p>
          <p className="text-sm">الحالة: {LABEL[order.status] ?? order.status}</p>
        </div>
        <div className="print:hidden">
          <PrintButton />
        </div>
      </div>

      <section className="mb-6 grid grid-cols-2 gap-4 text-sm print:mb-4">
        <div>
          <p className="font-semibold">العميل</p>
          <p>{order.customerName}</p>
          <p dir="ltr">{order.customerPhone}</p>
          {order.customerEmail ? <p dir="ltr">{order.customerEmail}</p> : null}
        </div>
        <div>
          <p className="font-semibold">العنوان</p>
          <p>{order.city}{order.area ? ` — ${order.area}` : ''}</p>
          <p>{order.addressLine}</p>
          {order.notes ? <p className="text-neutral-600">ملاحظات: {order.notes}</p> : null}
        </div>
      </section>

      <table className="mb-4 w-full border-collapse text-sm">
        <thead>
          <tr className="border-b border-black text-start">
            <th className="p-2 text-start">المنتج</th>
            <th className="p-2 text-start">SKU</th>
            <th className="p-2 text-start">الكمية</th>
            <th className="p-2 text-start">السعر</th>
            <th className="p-2 text-start">الإجمالي</th>
          </tr>
        </thead>
        <tbody>
          {order.items.map((item, index) => (
            <tr key={`${item.sku}-${index}`} className="border-b border-neutral-300">
              <td className="p-2">{item.nameAr}</td>
              <td className="p-2" dir="ltr">{item.sku}</td>
              <td className="p-2">{item.quantity}</td>
              <td className="p-2">{formatMoney(item.unitPrice)}</td>
              <td className="p-2">{formatMoney(item.lineTotal)}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <section className="ms-auto w-64 text-sm">
        <div className="flex justify-between border-b border-neutral-300 py-1"><span>المنتجات</span><span>{formatMoney(order.subtotal)}</span></div>
        <div className="flex justify-between border-b border-neutral-300 py-1">
          <span>الخصم{order.couponCode ? ` (${order.couponCode})` : ''}</span>
          <span>{formatMoney(order.discountTotal)}</span>
        </div>
        <div className="flex justify-between border-b border-neutral-300 py-1"><span>الشحن</span><span>{formatMoney(order.shippingFee)}</span></div>
        <div className="flex justify-between py-1 text-base font-bold"><span>الإجمالي</span><span>{formatMoney(order.total)}</span></div>
      </section>

      <p className="mt-8 text-xs text-neutral-500">الدفع عند الاستلام. الأسعار نهائية وشاملة أي ضريبة.</p>
    </main>
  );
}
