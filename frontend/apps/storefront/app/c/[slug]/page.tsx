import Link from 'next/link';
import { notFound } from 'next/navigation';
import { ProductCard } from '@shop/ui';
import { FilterChips, FilterSidebar } from '@/components/filter-sidebar';
import { MobileFilterSheet } from '@/components/mobile-filter-sheet';
import { SortSelect } from '@/components/sort-select';
import { fetchCategory, fetchProducts } from '@/lib/products';
import { breadcrumbJsonLd } from '@/lib/structured-data';
import type { Metadata } from 'next';

type Params = Record<string, string | string[] | undefined>;

export async function generateMetadata({ params }: { params: Promise<{ slug: string }> }): Promise<Metadata> {
  const { slug } = await params;
  const category = await fetchCategory(slug);

  return category === null
    ? { title: 'قسم غير موجود' }
    : {
        title: category.nameAr,
        description: category.description ?? `${category.nameAr} — تصفّح المنتجات والأسعار.`,
        alternates: { canonical: `/c/${category.slug}` }
      };
}

/** 04 §4: breadcrumb, the category title with its count, the filter column and a four-column grid. */
export default async function CategoryPage({
  params,
  searchParams
}: {
  params: Promise<{ slug: string }>;
  searchParams: Promise<Params>;
}) {
  const { slug } = await params;
  const search = await searchParams;
  const category = await fetchCategory(slug);

  if (category === null) {
    notFound();
  }

  const page = await fetchProducts({ ...search, categorySlug: slug, pageSize: '24' });
  const basePath = `/c/${slug}`;

  const labels: Record<string, string> = {
    brandId: page.facets.brands.find((brand) => brand.id === search.brandId)?.name ?? 'براند',
    onSale: 'العروض فقط',
    inStock: 'المتوفر فقط',
    q: `بحث: ${String(search.q ?? '')}`
  };

  const baseUrl = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';
  const trail = [{ name: 'الرئيسية', url: baseUrl }, ...category.breadcrumb.map((crumb) => ({ name: crumb.name, url: `${baseUrl}/c/${crumb.slug}` }))];

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-4 px-4 py-4">
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(breadcrumbJsonLd(trail)) }} />
      <nav className="flex flex-wrap items-center gap-1 text-xs text-content-secondary">
        <Link href="/" className="hover:text-brand-600">الرئيسية</Link>
        {category.breadcrumb.map((crumb) => (
          <span key={crumb.slug} className="flex items-center gap-1">
            <span aria-hidden>/</span>
            <Link href={`/c/${crumb.slug}`} className="hover:text-brand-600">{crumb.name}</Link>
          </span>
        ))}
      </nav>

      <header className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h1 className="text-xl font-bold text-content-primary">{category.nameAr}</h1>
          <p className="text-sm text-content-secondary">{page.total} منتج</p>
        </div>
        <div className="flex items-center gap-2">
          <MobileFilterSheet facets={page.facets} params={search} basePath={basePath} />
          <SortSelect value={typeof search.sort === 'string' ? search.sort : 'newest'} basePath={basePath} params={search} />
        </div>
      </header>

      <FilterChips params={search} basePath={basePath} labels={labels} />

      <div className="flex gap-5">
        <FilterSidebar facets={page.facets} params={search} basePath={basePath} />

        <div className="flex-1">
          {page.items.length === 0 ? (
            <p className="rounded-lg border border-border bg-surface p-6 text-center text-sm text-content-secondary">
              لا توجد منتجات مطابقة. جرّب إزالة بعض الفلاتر.
            </p>
          ) : (
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              {page.items.map((product) => (
                <ProductCard
                  key={product.id}
                  product={{
                    id: product.id,
                    slug: product.slug,
                    name: product.name,
                    brandName: product.brandName,
                    imageUrl: product.imageUrl,
                    price: product.price,
                    salePrice: product.salePrice,
                    discountPercent: product.discountPercent,
                    stockStatus: product.stockStatus,
                    badges: product.badges
                  }}
                />
              ))}
            </div>
          )}

          {page.totalPages > 1 ? (
            <nav className="mt-5 flex items-center justify-center gap-2 text-sm">
              {Array.from({ length: page.totalPages }, (_, index) => index + 1).map((number) => {
                const query = new URLSearchParams();

                for (const [key, value] of Object.entries(search)) {
                  if (typeof value === 'string' && value.length > 0 && key !== 'page') {
                    query.set(key, value);
                  }
                }

                query.set('page', String(number));

                return (
                  <Link
                    key={number}
                    href={`${basePath}?${query.toString()}`}
                    className={`rounded-md border px-2.5 py-1 ${number === page.page ? 'border-brand-600 bg-brand-50 text-brand-600' : 'border-border text-content-secondary hover:border-brand-200'}`}
                  >
                    {number}
                  </Link>
                );
              })}
            </nav>
          ) : null}
        </div>
      </div>
    </main>
  );
}
