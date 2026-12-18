import Link from 'next/link';
import { Card } from '@shop/ui';
import { ProductForm, type ProductFormValues, type ProductImageRow } from '@/components/product-form';
import { apiFetch, type BrandRow, type CategoryNode } from '@/lib/api';

export const dynamic = 'force-dynamic';

type ProductDetail = {
  id: string;
  sku: string;
  barcode: string | null;
  nameAr: string;
  nameEn: string | null;
  slug: string;
  brandId: string | null;
  shortDescAr: string | null;
  descriptionAr: string | null;
  specifications: { labelAr: string; valueAr: string; labelEn: string | null; valueEn: string | null }[];
  price: number;
  discountType: 'Percent' | 'Fixed' | null;
  discountValue: number | null;
  discountStartsAt: string | null;
  discountEndsAt: string | null;
  stockQty: number;
  lowStockThreshold: number;
  status: string;
  categoryIds: string[];
  primaryCategoryId: string | null;
  tagIds: string[];
  seoTitle: string | null;
  seoDescription: string | null;
  images: ProductImageRow[];
};

const toLocalInput = (value: string | null) => (value ? new Date(value).toISOString().slice(0, 16) : '');

export default async function EditProductPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;

  const [product, categories, brands, tags] = await Promise.all([
    apiFetch<ProductDetail>(`/api/v1/admin/products/${id}`),
    apiFetch<CategoryNode[]>('/api/v1/admin/categories'),
    apiFetch<BrandRow[]>('/api/v1/admin/brands'),
    apiFetch<{ id: string; nameAr: string }[]>('/api/v1/admin/tags')
  ]);

  if (product === null || categories === null || brands === null) {
    return (
      <Card className="p-6">
        <p className="text-content-primary">تعذر تحميل المنتج.</p>
        <Link href="/products" className="mt-2 inline-block text-sm text-brand-600">
          رجوع للمنتجات
        </Link>
      </Card>
    );
  }

  const initial: ProductFormValues = {
    sku: product.sku,
    barcode: product.barcode ?? '',
    nameAr: product.nameAr,
    nameEn: product.nameEn ?? '',
    slug: product.slug,
    brandId: product.brandId ?? '',
    shortDescAr: product.shortDescAr ?? '',
    descriptionAr: product.descriptionAr ?? '',
    price: String(product.price),
    // The API sends enums as camelCase strings (08), so the comparison cannot assume PascalCase.
    discountType: product.discountType?.toLowerCase() === 'percent' ? 'percent' : product.discountType?.toLowerCase() === 'fixed' ? 'fixed' : '',
    discountValue: product.discountValue === null ? '' : String(product.discountValue),
    discountStartsAt: toLocalInput(product.discountStartsAt),
    discountEndsAt: toLocalInput(product.discountEndsAt),
    stockQty: String(product.stockQty),
    lowStockThreshold: String(product.lowStockThreshold),
    status: product.status.toLowerCase() === 'published' ? 'published' : 'draft',
    categoryIds: product.categoryIds ?? [],
    primaryCategoryId: product.primaryCategoryId ?? '',
    tagIds: product.tagIds ?? [],
    seoTitle: product.seoTitle ?? '',
    seoDescription: product.seoDescription ?? '',
    specifications: (product.specifications ?? []).map((row) => ({
      labelAr: row.labelAr,
      valueAr: row.valueAr,
      labelEn: row.labelEn ?? '',
      valueEn: row.valueEn ?? ''
    }))
  };

  return (
    <ProductForm
      mode="edit"
      productId={product.id}
      initial={initial}
      images={product.images ?? []}
      categories={categories}
      brands={brands}
      tags={tags ?? []}
    />
  );
}
