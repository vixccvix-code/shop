'use client';

import Link from 'next/link';
import { useState } from 'react';
import { formatMoney } from '@shop/ui';
import type { Facets } from '@/lib/products';

type Params = Record<string, string | string[] | undefined>;

function hrefWith(params: Params, changes: Record<string, string | undefined>): string {
  const next = new URLSearchParams();

  for (const [key, value] of Object.entries(params)) {
    if (typeof value === 'string' && value.length > 0 && !(key in changes)) {
      next.set(key, value);
    }
  }

  for (const [key, value] of Object.entries(changes)) {
    if (value) {
      next.set(key, value);
    }
  }

  const query = next.toString();

  return query ? `?${query}` : '?';
}

/**
 * 04 §4 and T205's line: on mobile the filter column becomes a button that opens a bottom sheet. The
 * sheet holds the same links the desktop column does, so both views drive the same URLs.
 */
export function MobileFilterSheet({ facets, params, basePath }: { facets: Facets; params: Params; basePath: string }) {
  const [open, setOpen] = useState(false);
  const activeBrand = typeof params.brandId === 'string' ? params.brandId : undefined;
  const onSale = params.onSale === 'true';
  const inStock = params.inStock === 'true';

  return (
    <div className="md:hidden">
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="rounded-md border border-border bg-surface px-3 py-1.5 text-sm text-content-primary"
      >
        تصفية
      </button>

      {open ? (
        <div className="fixed inset-0 z-40 flex flex-col justify-end bg-black/40" onClick={() => setOpen(false)}>
          <div
            className="max-h-[80vh] overflow-y-auto rounded-t-xl bg-surface p-4"
            onClick={(event) => event.stopPropagation()}
            role="dialog"
            aria-label="تصفية النتائج"
          >
            <div className="mb-3 flex items-center justify-between">
              <p className="text-base font-semibold text-content-primary">تصفية</p>
              <button type="button" onClick={() => setOpen(false)} className="text-sm text-content-secondary">
                إغلاق ✕
              </button>
            </div>

            {facets.brands.length > 0 ? (
              <section className="mb-4">
                <h3 className="mb-2 text-sm font-semibold text-content-primary">البراند</h3>
                <ul className="flex flex-col gap-1">
                  {facets.brands.slice(0, 8).map((brand) => (
                    <li key={brand.id}>
                      <Link
                        href={`${basePath}${hrefWith(params, { brandId: activeBrand === brand.id ? undefined : brand.id, page: undefined })}`}
                        onClick={() => setOpen(false)}
                        className={`flex items-center justify-between text-sm ${activeBrand === brand.id ? 'font-semibold text-brand-600' : 'text-content-secondary'}`}
                      >
                        <span>{brand.name}</span>
                        <span className="text-xs text-content-muted">{brand.count}</span>
                      </Link>
                    </li>
                  ))}
                </ul>
              </section>
            ) : null}

            <section className="mb-4">
              <h3 className="mb-2 text-sm font-semibold text-content-primary">السعر</h3>
              <p className="text-sm text-content-secondary" dir="ltr">
                {formatMoney(facets.minPrice)} - {formatMoney(facets.maxPrice)}
              </p>
            </section>

            <section className="flex flex-col gap-2">
              <Link
                href={`${basePath}${hrefWith(params, { onSale: onSale ? undefined : 'true', page: undefined })}`}
                onClick={() => setOpen(false)}
                className={`text-sm ${onSale ? 'font-semibold text-brand-600' : 'text-content-secondary'}`}
              >
                العروض فقط ({facets.onSale})
              </Link>
              <Link
                href={`${basePath}${hrefWith(params, { inStock: inStock ? undefined : 'true', page: undefined })}`}
                onClick={() => setOpen(false)}
                className={`text-sm ${inStock ? 'font-semibold text-brand-600' : 'text-content-secondary'}`}
              >
                المتوفر فقط ({facets.inStock})
              </Link>
            </section>
          </div>
        </div>
      ) : null}
    </div>
  );
}
