import { Card } from '@shop/ui';
import Link from 'next/link';
import { ProductForm, emptyValues } from '@/components/product-form';
import { apiFetch, type BrandRow, type CategoryNode } from '@/lib/api';

export const dynamic = 'force-dynamic';

/** 05 §4.2 in create mode. Images need a saved product, so the form says so rather than faking it. */
export default async function NewProductPage() {
  const [categories, brands, tags] = await Promise.all([
    apiFetch<CategoryNode[]>('/api/v1/admin/categories'),
    apiFetch<BrandRow[]>('/api/v1/admin/brands'),
    apiFetch<{ id: string; nameAr: string }[]>('/api/v1/admin/tags')
  ]);

  if (categories === null || brands === null) {
    return (
      <Card className="p-6">
        <p className="text-content-primary">تعذر تحميل بيانات النموذج.</p>
        <Link href="/products" className="mt-2 inline-block text-sm text-brand-600">
          رجوع للمنتجات
        </Link>
      </Card>
    );
  }

  return <ProductForm mode="create" initial={emptyValues} images={[]} categories={categories} brands={brands} tags={tags ?? []} />;
}
