import { Card } from '@shop/ui';
import { SimpleCatalogScreen } from '@/components/simple-catalog-screen';
import { apiFetch, type BrandRow } from '@/lib/api';

export const dynamic = 'force-dynamic';

export default async function BrandsPage() {
  const brands = await apiFetch<(BrandRow & { nameEn: string | null; isActive: boolean })[]>('/api/v1/admin/brands');

  if (brands === null) {
    return <Card className="p-6">تعذر تحميل البراندات.</Card>;
  }

  return (
    <SimpleCatalogScreen
      title="البراندات"
      endpoint="/api/admin/brands"
      hasActive
      fields={[
        { key: 'nameAr', label: 'الاسم (عربي)' },
        { key: 'nameEn', label: 'الاسم (إنجليزي)', ltr: true },
        { key: 'slug', label: 'الرابط (slug)', ltr: true }
      ]}
      rows={brands.map((brand) => ({ id: brand.id, nameAr: brand.nameAr, nameEn: brand.nameEn, slug: brand.slug, isActive: brand.isActive }))}
    />
  );
}
