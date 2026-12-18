'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { formatMoney } from '@shop/ui';
import { useCart } from './cart-provider';

type ValidatedLine = { productId: string; slug: string; nameAr: string; qty: number; salePrice: number; lineTotal: number; availableStock: number; problem: string | null };
type CartView = { lines: ValidatedLine[]; subtotal: number; discountTotal: number; itemCount: number; removedProductIds: string[] };

export function CartPage() {
  const { items, setQty, remove } = useCart();
  const [view, setView] = useState<CartView | null>(null);
  const [pricing, setPricing] = useState(false);

  useEffect(() => {
    if (items.length === 0) {
      setView(null);
      return;
    }

    let cancelled = false;
    setPricing(true);

    void (async () => {
      const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080'}/api/v1/cart/validate`, {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify(items.map((item) => ({ productId: item.productId, qty: item.qty })))
      }).catch(() => null);

      if (!cancelled && response?.ok) {
        const body = (await response.json()) as CartView;
        setView(body);
        setPricing(false);

        // A line the API dropped no longer exists, so it leaves the cart too.
        for (const id of body.removedProductIds) {
          remove(id);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [items, remove]);

  const total = view?.lines.reduce((sum, line) => sum + line.lineTotal, 0) ?? 0;
  const saved = view?.discountTotal ?? 0;

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-4 px-4 py-4">
      <h1 className="text-xl font-bold text-content-primary">السلة</h1>

      {items.length === 0 ? (
        <div className="rounded-lg border border-border bg-surface p-6 text-center text-sm text-content-secondary">
          السلة فاضية.{' '}
          <Link href="/" className="text-brand-600 hover:underline">
            تصفّح المنتجات
          </Link>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
          <ul className="flex flex-col gap-2 lg:col-span-2">
            {items.map((item) => {
              const line = view?.lines.find((entry) => entry.productId === item.productId);

              return (
                <li key={item.productId} className="flex items-center gap-3 rounded-lg border border-border bg-surface p-3">
                  {item.imageUrl ? (
                    // eslint-disable-next-line
                    <img src={item.imageUrl} alt="" loading="lazy" decoding="async" className="h-20 w-20 rounded-sm bg-white object-contain" />
                  ) : (
                    <div className="h-20 w-20 rounded-sm bg-page" />
                  )}

                  <div className="flex flex-1 flex-col gap-1">
                    <Link href={`/p/${item.slug}`} className="text-sm text-content-primary hover:text-brand-600">
                      {item.name}
                    </Link>
                    <span className="text-xs text-content-secondary">{line ? formatMoney(line.salePrice) : '—'}</span>
                    {line?.problem ? <span className="text-[11px] text-warning-600">{line.problem}</span> : null}
                  </div>

                  <div className="flex items-center gap-2">
                    <button type="button" aria-label="أقل" onClick={() => setQty(item.productId, item.qty - 1)} className="h-7 w-7 rounded-sm border border-border">−</button>
                    <span className="text-sm">{item.qty}</span>
                    <button type="button" aria-label="أكثر" onClick={() => setQty(item.productId, item.qty + 1)} className="h-7 w-7 rounded-sm border border-border">+</button>
                  </div>

                  <span className="w-24 text-end text-sm font-semibold text-danger-600">{line ? formatMoney(line.lineTotal) : '—'}</span>
                  <button type="button" onClick={() => remove(item.productId)} className="text-xs text-danger-600">حذف</button>
                </li>
              );
            })}
          </ul>

          <aside className="h-fit rounded-lg border border-border bg-surface p-4">
            <p className="mb-2 text-sm font-semibold text-content-primary">ملخص السلة</p>
            <div className="flex justify-between text-sm text-content-secondary">
              <span>الإجمالي قبل الخصم</span>
              <span>{view ? formatMoney(view.subtotal) : '—'}</span>
            </div>
            <div className="flex justify-between text-sm text-success-600">
              <span>الخصم</span>
              <span>{saved > 0 ? `- ${formatMoney(saved)}` : formatMoney(0)}</span>
            </div>
            <div className="mt-2 flex justify-between border-t border-border pt-2 text-base font-bold text-danger-600">
              <span>الإجمالي</span>
              <span data-testid="cart-page-total">{pricing || view === null ? 'جارٍ الحساب…' : formatMoney(total)}</span>
            </div>

            <Link href="/checkout" className="mt-3 block rounded-md bg-brand-600 px-4 py-2.5 text-center text-sm font-semibold text-white">
              إتمام الطلب
            </Link>
            <p className="mt-2 text-center text-[11px] text-content-muted">الدفع عند الاستلام. الأسعار نهائية.</p>
          </aside>
        </div>
      )}
    </main>
  );
}
