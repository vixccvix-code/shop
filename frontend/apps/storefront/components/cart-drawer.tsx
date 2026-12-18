'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { formatMoney } from '@shop/ui';
import { useCart } from './cart-provider';

type ValidatedLine = { productId: string; nameAr: string; qty: number; salePrice: number; lineTotal: number; availableStock: number; problem: string | null };
type CartView = { lines: ValidatedLine[]; subtotal: number; discountTotal: number; itemCount: number; removedProductIds: string[] };

/**
 * T401: the drawer the header's cart opens. It shows what the cart holds and asks the API to re-price it,
 * so a price that moved since the item was added shows up here rather than at checkout.
 */
export function CartDrawer() {
  const { items, open, setOpen, setQty, remove } = useCart();
  const [view, setView] = useState<CartView | null>(null);
  const [pricing, setPricing] = useState(false);

  useEffect(() => {
    if (!open || items.length === 0) {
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

      if (!cancelled) {
        setView(response?.ok ? ((await response.json()) as CartView) : null);
        setPricing(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [open, items]);

  if (!open) {
    return null;
  }

  const total = view?.lines.reduce((sum, line) => sum + line.lineTotal, 0) ?? 0;

  return (
    <div className="fixed inset-0 z-50 flex justify-start bg-black/40" onClick={() => setOpen(false)}>
      <aside
        className="flex h-full w-full max-w-md flex-col bg-surface p-4 pb-6 shadow-e3"
        onClick={(event) => event.stopPropagation()}
        aria-label="السلة"
      >
        <div className="mb-3 flex items-center justify-between">
          <p className="text-base font-semibold text-content-primary">السلة</p>
          <button type="button" onClick={() => setOpen(false)} className="text-sm text-content-secondary">إغلاق ✕</button>
        </div>

        {items.length === 0 ? (
          <p className="rounded-md border border-border bg-page p-4 text-sm text-content-secondary">السلة فاضية.</p>
        ) : (
          <>
            <ul className="flex min-h-0 flex-1 flex-col gap-2 overflow-y-auto">
              {items.map((item) => {
                const line = view?.lines.find((entry) => entry.productId === item.productId);

                return (
                  <li key={item.productId} className="flex gap-2 rounded-md border border-border bg-page p-2">
                    {item.imageUrl ? (
                      // eslint-disable-next-line
                      <img src={item.imageUrl} alt="" loading="lazy" decoding="async" className="h-16 w-16 rounded-sm bg-white object-contain" />
                    ) : (
                      <div className="h-16 w-16 rounded-sm bg-white" />
                    )}

                    <div className="flex flex-1 flex-col gap-1">
                      <span className="text-sm text-content-primary">{item.name}</span>
                      <span className="text-xs text-content-secondary">
                        {line ? formatMoney(line.salePrice) : '—'} × {item.qty}
                      </span>
                      {line?.problem ? <span className="text-[11px] text-warning-600">{line.problem}</span> : null}

                      <div className="flex items-center gap-2">
                        <button type="button" aria-label="أقل" onClick={() => setQty(item.productId, item.qty - 1)} className="h-6 w-6 rounded-sm border border-border">−</button>
                        <span className="text-sm">{item.qty}</span>
                        <button type="button" aria-label="أكثر" onClick={() => setQty(item.productId, item.qty + 1)} className="h-6 w-6 rounded-sm border border-border">+</button>
                        <button type="button" onClick={() => remove(item.productId)} className="ms-auto text-xs text-danger-600">حذف</button>
                      </div>
                    </div>
                  </li>
                );
              })}
            </ul>

            <div className="mt-3 flex items-center justify-between border-t border-border pt-3">
              <span className="text-sm text-content-secondary">الإجمالي</span>
              {/* A total of zero beside a full cart reads as free; until the server has priced it, say so. */}
              {pricing || view === null ? (
                <span className="text-sm text-content-muted" data-testid="cart-total">جارٍ حساب الإجمالي…</span>
              ) : (
                <span className="text-base font-bold text-danger-600" data-testid="cart-total">{formatMoney(total)}</span>
              )}
            </div>

            <Link
              href="/cart"
              onClick={() => setOpen(false)}
              className="mt-3 rounded-md bg-brand-600 px-4 py-2.5 text-center text-sm font-semibold text-white"
            >
              إتمام الطلب
            </Link>
          </>
        )}
      </aside>
    </div>
  );
}
