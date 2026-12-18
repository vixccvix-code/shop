'use client';

import { formatMoney } from '../format-money';
import { cn } from '../lib/cn';

export type ProductCardData = {
  id: string;
  slug: string;
  name: string;
  brandName?: string | null;
  imageUrl?: string | null;
  price: number;
  salePrice: number;
  discountPercent: number;
  stockStatus: 'in_stock' | 'low' | 'out';
  badges?: string[];
  isWishlisted?: boolean;
};

/** 04 §2.3: the price in red, the old price struck through, and the discount as a small badge. */
export function PriceTag({ price, salePrice, discountPercent, className }: { price: number; salePrice: number; discountPercent: number; className?: string }) {
  const onSale = salePrice < price;

  return (
    // One row at every width: the carousel card is narrower than the listing card, and letting the price
    // wrap put the discount badge on a line of its own, which reads as a different card.
    <div className={cn('flex flex-nowrap items-center gap-1 overflow-hidden whitespace-nowrap', className)}>
      <span className="text-sm font-bold text-danger-600">{formatMoney(salePrice)}</span>
      {onSale ? <span className="hidden text-[11px] text-content-muted line-through sm:inline">{formatMoney(price)}</span> : null}
      {onSale && discountPercent > 0 ? <DiscountBadge percent={discountPercent} /> : null}
    </div>
  );
}

export function DiscountBadge({ percent }: { percent: number }) {
  return (
    <span className="shrink-0 rounded-sm bg-success-50 px-1 text-[11px] font-semibold text-success-600">
      -{percent}%
    </span>
  );
}

/** 04 §2.3: a red dot with the words, because colour alone is not a label. */
export function StockBadge({ status }: { status: ProductCardData['stockStatus'] }) {
  if (status === 'in_stock') {
    return null;
  }

  const out = status === 'out';

  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-sm px-1.5 py-0.5 text-[11px] font-medium',
        out ? 'bg-danger-50 text-danger-600' : 'bg-warning-50 text-warning-600'
      )}
    >
      <span aria-hidden className="h-1.5 w-1.5 rounded-full bg-current" />
      {out ? 'نفد' : 'بكميات محدودة'}
    </span>
  );
}

/**
 * The card links with a plain anchor rather than next/link: this is a package primitive, and a package
 * that imports the framework's router cannot be used outside it. The apps wrap it where client-side
 * navigation matters.
 */
export function ProductCard({ product, onAdd }: { product: ProductCardData; onAdd?: (id: string) => void }) {
  return (
    <article className="group relative flex flex-col gap-2 rounded-lg border border-border bg-surface p-2 shadow-e1 transition-shadow hover:shadow-e2">
      <a href={`/p/${product.slug}`} className="relative block">
        <div className="relative aspect-square overflow-hidden rounded-md bg-white">
          {product.imageUrl ? (
            <img src={product.imageUrl} alt={product.name} className="h-full w-full object-contain" />
          ) : (
            <div className="flex h-full items-center justify-center text-xs text-content-muted">بدون صورة</div>
          )}
        </div>

        {product.isWishlisted ? (
          <span className="absolute start-1 top-1 text-danger-600" aria-label="في المفضلة">♥</span>
        ) : (
          <span className="absolute start-1 top-1 text-content-muted" aria-hidden>♡</span>
        )}

        <div className="absolute bottom-1 start-1">
          <StockBadge status={product.stockStatus} />
        </div>

        {onAdd ? (
          <button
            type="button"
            aria-label={`أضف ${product.name} للسلة`}
            onClick={(event) => {
              event.preventDefault();
              onAdd(product.id);
            }}
            className="absolute bottom-1 end-1 flex h-8 w-8 items-center justify-center rounded-full bg-brand-600 text-lg font-bold text-white shadow-e2"
          >
            +
          </button>
        ) : null}
      </a>

      <div className="flex flex-col gap-0.5 px-1">
        {product.brandName ? <span className="text-[11px] text-content-muted">{product.brandName}</span> : null}
        <a href={`/p/${product.slug}`} className="line-clamp-2 text-sm font-medium text-content-primary hover:text-brand-600">
          {product.name}
        </a>
      </div>

      <div className="mt-auto px-1 pb-1">
        <PriceTag price={product.price} salePrice={product.salePrice} discountPercent={product.discountPercent} />
      </div>
    </article>
  );
}

/** 04 §2.3: one draggable row with round arrows at the ends. */
export function ProductCarousel({
  title,
  seeAllHref,
  products
}: {
  title: string;
  seeAllHref?: string;
  products: ProductCardData[];
}) {
  if (products.length === 0) {
    return null;
  }

  return (
    <section className="flex flex-col gap-3">
      <header className="flex items-center justify-between">
        <h2 className="text-base font-bold text-content-primary">{title}</h2>
        {seeAllHref ? (
          <a href={seeAllHref} className="text-xs text-brand-600 hover:underline">
            مشاهدة الكل
          </a>
        ) : null}
      </header>

      <div className="flex snap-x gap-3 overflow-x-auto pb-2">
        {products.map((product) => (
          <div key={product.id} className="w-[10rem] shrink-0 snap-start sm:w-[12rem]">
            <ProductCard product={product} />
          </div>
        ))}
      </div>
    </section>
  );
}
