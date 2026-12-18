import Link from 'next/link';
import type { Facets } from '@/lib/products';
import { formatMoney } from '@shop/ui';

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
 * 04 §4: the desktop filter column. Every filter is a link, so the page stays a server component and a
 * filtered view can be shared as a URL — which is also what makes the chips and the pager simple.
 */
export function FilterSidebar({ facets, params, basePath }: { facets: Facets; params: Params; basePath: string }) {
  const activeBrand = typeof params.brandId === 'string' ? params.brandId : undefined;
  const onSale = params.onSale === 'true';
  const inStock = params.inStock === 'true';

  return (
    <aside className="hidden w-[14rem] shrink-0 flex-col gap-5 md:flex">
      {facets.brands.length > 0 ? (
      <section>
        <h3 className="mb-2 text-sm font-semibold text-content-primary">البراند</h3>
        <ul className="flex flex-col gap-1">
          {facets.brands.slice(0, 8).map((brand) => (
            <li key={brand.id}>
              <Link
                href={`${basePath}${hrefWith(params, { brandId: activeBrand === brand.id ? undefined : brand.id, page: undefined })}`}
                className={`flex items-center justify-between text-sm ${activeBrand === brand.id ? 'font-semibold text-brand-600' : 'text-content-secondary hover:text-brand-600'}`}
              >
                <span>{brand.name}</span>
                <span className="text-xs text-content-muted">{brand.count}</span>
              </Link>
            </li>
          ))}
        </ul>
      </section>
      ) : null}

      <section>
        <h3 className="mb-2 text-sm font-semibold text-content-primary">السعر</h3>
        <p className="text-sm text-content-secondary" dir="ltr">
          {formatMoney(facets.minPrice)} - {formatMoney(facets.maxPrice)}
        </p>
      </section>

      <section className="flex flex-col gap-2">
        <Link
          href={`${basePath}${hrefWith(params, { onSale: onSale ? undefined : 'true', page: undefined })}`}
          className={`text-sm ${onSale ? 'font-semibold text-brand-600' : 'text-content-secondary hover:text-brand-600'}`}
        >
          العروض فقط ({facets.onSale})
        </Link>
        <Link
          href={`${basePath}${hrefWith(params, { inStock: inStock ? undefined : 'true', page: undefined })}`}
          className={`text-sm ${inStock ? 'font-semibold text-brand-600' : 'text-content-secondary hover:text-brand-600'}`}
        >
          المتوفر فقط ({facets.inStock})
        </Link>
      </section>
    </aside>
  );
}

/** 04 §4: the applied filters as chips with a clear-all link. */
export function FilterChips({ params, basePath, labels }: { params: Params; basePath: string; labels: Record<string, string> }) {
  const chips = Object.entries(params)
    .filter(([key, value]) => typeof value === 'string' && value.length > 0 && ['brandId', 'onSale', 'inStock', 'q', 'minPrice', 'maxPrice'].includes(key))
    .map(([key, value]) => ({ key, label: labels[key] ?? `${key}: ${String(value)}` }));

  if (chips.length === 0) {
    return null;
  }

  return (
    <div className="flex flex-wrap items-center gap-2">
      {chips.map((chip) => (
        <Link
          key={chip.key}
          href={`${basePath}${hrefWith(params, { [chip.key]: undefined, page: undefined })}`}
          className="rounded-full border border-border bg-surface px-2 py-0.5 text-xs text-content-secondary hover:border-danger-200 hover:text-danger-600"
        >
          {chip.label} ✕
        </Link>
      ))}
      <Link href={basePath} className="text-xs text-brand-600 hover:underline">
        مسح الكل
      </Link>
    </div>
  );
}
