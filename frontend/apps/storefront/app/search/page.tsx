import Link from 'next/link';
import { ProductCard } from '@shop/ui';
import { fetchProducts } from '@/lib/products';

/** T207: the search results page, the same grid the listing uses, driven by ?q=. */
export default async function SearchPage({ searchParams }: { searchParams: Promise<Record<string, string | string[] | undefined>> }) {
  const search = await searchParams;
  const term = typeof search.q === 'string' ? search.q : '';
  const page = await fetchProducts({ ...search, q: term, pageSize: '24' });

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-4 px-4 py-4">
      <header className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h1 className="text-xl font-bold text-content-primary">نتائج البحث</h1>
          <p className="text-sm text-content-secondary">
            {term ? `عن «${term}» — ${page.total} منتج` : 'اكتب كلمة للبحث'}
          </p>
        </div>
      </header>

      {page.items.length === 0 ? (
        <div className="rounded-lg border border-border bg-surface p-6 text-center text-sm text-content-secondary">
          <p>لا توجد منتجات مطابقة.</p>
          <p className="mt-1">
            جرّب كلمة أقصر، أو{' '}
            <Link href="/" className="text-brand-600 hover:underline">
              تصفّح الأقسام
            </Link>
            .
          </p>
        </div>
      ) : (
        <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
          {page.items.map((product) => (
            <ProductCard key={product.id} product={product} />
          ))}
        </div>
      )}
    </main>
  );
}
