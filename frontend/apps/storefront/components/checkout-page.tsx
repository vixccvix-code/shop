'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { formatMoney } from '@shop/ui';
import { useCart } from './cart-provider';

const api = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';

type Quote = { fee: number; freeShippingApplied: boolean; freeShippingThreshold: number | null; etaTextAr: string | null; city: string | null };

/**
 * T405: the checkout. Every number shown here comes from the server — the cart validation, the shipping
 * quote and the coupon — and the order itself is priced again when it is placed.
 */
export function CheckoutPage() {
  const { items, setQty, remove } = useCart();
  const [name, setName] = useState('');
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [city, setCity] = useState('القاهرة');
  const [area, setArea] = useState('');
  const [line, setLine] = useState('');
  const [notes, setNotes] = useState('');
  const [coupon, setCoupon] = useState('');
  const [couponState, setCouponState] = useState<{ valid: boolean; discount: number; errorCode: string | null } | null>(null);
  const [subtotal, setSubtotal] = useState(0);
  const [quote, setQuote] = useState<Quote | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [order, setOrder] = useState<{ orderNumber: string; total: number } | null>(null);

  // The subtotal after the products' own discounts, which is what the shipping threshold compares against.
  useEffect(() => {
    if (items.length === 0) {
      setSubtotal(0);
      return;
    }

    void (async () => {
      const response = await fetch(`${api}/api/v1/cart/validate`, {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify(items.map((item) => ({ productId: item.productId, qty: item.qty })))
      }).catch(() => null);

      if (response?.ok) {
        const body = (await response.json()) as { lines: { lineTotal: number }[]; removedProductIds: string[] };
        setSubtotal(body.lines.reduce((sum, item) => sum + item.lineTotal, 0));

        // A product that has gone since it was added leaves the cart here too, so the order the customer
        // sends is the order they can actually buy rather than one the server will refuse with a 409.
        for (const id of body.removedProductIds) {
          remove(id);
        }

        if (body.removedProductIds.length > 0) {
          setNotice('بعض المنتجات لم تعد متاحة وتم حذفها من السلة.');
        }
      }
    })();
  }, [items]);

  useEffect(() => {
    if (city.trim() === '') return;

    void (async () => {
      const response = await fetch(`${api}/api/v1/shipping/quote?city=${encodeURIComponent(city)}&area=${encodeURIComponent(area)}&subtotal=${subtotal}`).catch(() => null);

      if (response?.ok) {
        setQuote((await response.json()) as Quote);
      }
    })();
  }, [city, area, subtotal]);

  const checkCoupon = async () => {
    if (coupon.trim() === '') return;

    const response = await fetch(`${api}/api/v1/coupons/validate`, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ code: coupon.trim(), subtotal })
    }).catch(() => null);

    if (response?.ok) {
      setCouponState((await response.json()) as { valid: boolean; discount: number; errorCode: string | null });
    }
  };

  const place = async () => {
    setBusy(true);
    setError(null);

    const response = await fetch(`${api}/api/v1/orders`, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({
        customer: { name, phone, email: email || null },
        address: { city, area: area || null, line },
        notes: notes || null,
        couponCode: couponState?.valid ? coupon.trim() : null,
        items: items.map((item) => ({ productId: item.productId, quantity: item.qty }))
      })
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'order.failed');
      return;
    }

    const created = (await response.json()) as { orderNumber: string; total: number };
    setOrder(created);

    // The cart is done with once the order exists.
    for (const item of items) {
      remove(item.productId);
    }
  };

  if (order !== null) {
    return (
      <main className="mx-auto flex max-w-2xl flex-col items-center gap-3 px-4 py-10 text-center">
        <h1 className="text-xl font-bold text-content-primary">تم استلام طلبك</h1>
        <p className="text-sm text-content-secondary">رقم الطلب</p>
        <p className="text-2xl font-bold text-brand-600" dir="ltr">{order.orderNumber}</p>
        <p className="text-sm text-content-secondary">الإجمالي {formatMoney(order.total)} — الدفع عند الاستلام.</p>
        <p className="text-sm text-content-secondary">هنكلمك على {phone} لتأكيد الطلب.</p>
        <div className="mt-2 flex gap-2">
          <Link href={`/track?orderNumber=${order.orderNumber}&phone=${phone}`} className="rounded-md border border-border px-4 py-2 text-sm">
            تتبع الطلب
          </Link>
          <Link href="/" className="rounded-md bg-brand-600 px-4 py-2 text-sm text-white">
            متابعة التسوق
          </Link>
        </div>
      </main>
    );
  }

  const discount = couponState?.valid ? couponState.discount : 0;
  const fee = quote?.fee ?? 0;
  const total = Math.max(subtotal - discount, 0) + fee;

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-4 px-4 py-4">
      <h1 className="text-xl font-bold text-content-primary">إتمام الطلب</h1>

      {items.length === 0 ? (
        <div className="rounded-lg border border-border bg-surface p-6 text-center text-sm text-content-secondary">
          السلة فاضية.{' '}
          <Link href="/" className="text-brand-600 hover:underline">تصفّح المنتجات</Link>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
          <div className="flex flex-col gap-4 lg:col-span-2">
            <section className="rounded-lg border border-border bg-surface p-4">
              <p className="mb-3 text-sm font-semibold text-content-primary">بيانات التوصيل</p>
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <label className="flex flex-col gap-1 text-xs text-content-secondary">
                  الاسم
                  <input value={name} onChange={(event) => setName(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
                <label className="flex flex-col gap-1 text-xs text-content-secondary">
                  الموبايل
                  <input dir="ltr" value={phone} onChange={(event) => setPhone(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
                <label className="flex flex-col gap-1 text-xs text-content-secondary">
                  البريد (اختياري)
                  <input dir="ltr" value={email} onChange={(event) => setEmail(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
                <label className="flex flex-col gap-1 text-xs text-content-secondary">
                  المدينة
                  <input value={city} onChange={(event) => setCity(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
                <label className="flex flex-col gap-1 text-xs text-content-secondary">
                  المنطقة (اختياري)
                  <input value={area} onChange={(event) => setArea(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
                <label className="flex flex-col gap-1 text-xs text-content-secondary sm:col-span-2">
                  العنوان
                  <input value={line} onChange={(event) => setLine(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
                <label className="flex flex-col gap-1 text-xs text-content-secondary sm:col-span-2">
                  ملاحظات (اختياري)
                  <input value={notes} onChange={(event) => setNotes(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
                </label>
              </div>
              {quote?.etaTextAr ? <p className="mt-2 text-xs text-content-secondary">التوصيل: {quote.etaTextAr}</p> : null}
            </section>

            <section className="rounded-lg border border-border bg-surface p-4">
              <p className="mb-3 text-sm font-semibold text-content-primary">المنتجات</p>
              <ul className="flex flex-col gap-2">
                {items.map((item) => (
                  <li key={item.productId} className="flex items-center gap-2 text-sm">
                    <span className="flex-1">{item.name}</span>
                    <button type="button" aria-label="أقل" onClick={() => setQty(item.productId, item.qty - 1)} className="h-6 w-6 rounded-sm border border-border">−</button>
                    <span>{item.qty}</span>
                    <button type="button" aria-label="أكثر" onClick={() => setQty(item.productId, item.qty + 1)} className="h-6 w-6 rounded-sm border border-border">+</button>
                  </li>
                ))}
              </ul>
            </section>
          </div>

          <aside className="flex h-fit flex-col gap-3 rounded-lg border border-border bg-surface p-4">
            <p className="text-sm font-semibold text-content-primary">الملخص</p>

            <div className="flex gap-2">
              <input
                dir="ltr"
                value={coupon}
                onChange={(event) => setCoupon(event.target.value.toUpperCase())}
                placeholder="كود الخصم"
                className="flex-1 rounded-md border border-border px-3 py-2 text-sm"
              />
              <button type="button" onClick={checkCoupon} className="rounded-md border border-border px-3 text-sm">تطبيق</button>
            </div>
            {couponState ? (
              <p className={`text-xs ${couponState.valid ? 'text-success-600' : 'text-danger-600'}`}>
                {couponState.valid ? `الخصم ${formatMoney(couponState.discount)}` : couponState.errorCode}
              </p>
            ) : null}

            <div className="flex justify-between text-sm text-content-secondary">
              <span>المنتجات</span>
              <span>{formatMoney(subtotal)}</span>
            </div>
            <div className="flex justify-between text-sm text-success-600">
              <span>الخصم</span>
              <span>{discount > 0 ? `- ${formatMoney(discount)}` : formatMoney(0)}</span>
            </div>
            <div className="flex justify-between text-sm text-content-secondary">
              <span>الشحن</span>
              <span>{quote?.freeShippingApplied ? 'مجاني' : formatMoney(fee)}</span>
            </div>
            {quote?.freeShippingThreshold && !quote.freeShippingApplied ? (
              <p className="text-[11px] text-content-muted">
                باقي {formatMoney(quote.freeShippingThreshold - subtotal)} للشحن المجاني.
              </p>
            ) : null}
            <div className="flex justify-between border-t border-border pt-2 text-base font-bold text-danger-600">
              <span>الإجمالي</span>
              <span>{formatMoney(total)}</span>
            </div>

            {notice ? <p className="text-xs text-warning-600">{notice}</p> : null}
            {error ? <p className="text-sm text-danger-600">{error}</p> : null}

            <button
              type="button"
              onClick={place}
              disabled={busy || name.trim() === '' || phone.trim() === '' || line.trim() === ''}
              className="rounded-md bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white disabled:bg-neutral-300"
            >
              {busy ? 'جارٍ إنشاء الطلب…' : 'تأكيد الطلب (الدفع عند الاستلام)'}
            </button>
            <p className="text-center text-[11px] text-content-muted">الأسعار نهائية. الدفع عند الاستلام فقط.</p>
          </aside>
        </div>
      )}
    </main>
  );
}
