import Link from 'next/link';
import { Card } from '@shop/ui';
import { apiFetch, type BrandRow, type CategoryNode, type Paged, type ProductRow } from '@/lib/api';
import { ProductsScreen } from '@/components/products-screen';

export const dynamic = 'force-dynamic';

type SearchParams = Record<string, string | string[] | undefined>;

const read = (params: SearchParams, key: string) => {
  const value = params[key];
  return Array.isArray(value) ? value[0] : value;
};

/** 05 §4.1: the products list. Filters, the table, the bulk bar and the inline edits live in the client screen. */
export default async function ProductsPage({ searchParams }: { searchParams: Promise<SearchParams> }) {
  const params = await searchParams;

  const query = new URLSearchParams();
  for (const key of ['q', 'categoryId', 'brandId', 'status', 'sort', 'page', 'pageSize']) {
    const value = read(params, key);
    if (value) query.set(key, value);
  }
  if (read(params, 'stock') === 'low') query.set('inStock', 'true');
  if (read(params, 'stock') === 'out') query.set('inStock', 'false');
  if (read(params, 'onSale') === '1') query.set('onSale', 'true');

  const [products, categories, brands] = await Promise.all([
    apiFetch<Paged<ProductRow>>(`/api/v1/admin/products?${query.toString()}`),
    apiFetch<CategoryNode[]>('/api/v1/admin/categories'),
    apiFetch<BrandRow[]>('/api/v1/admin/brands')
  ]);

  if (products === null) {
    return (
      <Card className="p-6">
        <p className="text-content-primary">تعذر تحميل المنتجات.</p>
        <Link href="/login" className="mt-2 inline-block text-sm text-brand-600">
          تسجيل الدخول من جديد
        </Link>
      </Card>
    );
  }

  return (
    <ProductsScreen
      products={products}
      categories={categories ?? []}
      brands={brands ?? []}
      filters={{
        q: read(params, 'q') ?? '',
        categoryId: read(params, 'categoryId') ?? '',
        brandId: read(params, 'brandId') ?? '',
        status: read(params, 'status') ?? '',
        stock: read(params, 'stock') ?? '',
        onSale: read(params, 'onSale') === '1',
        sort: read(params, 'sort') ?? 'newest',
        page: Number(read(params, 'page') ?? 1),
        pageSize: Number(read(params, 'pageSize') ?? 20)
      }}
    />
  );
}
