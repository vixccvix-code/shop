import { Card } from '@shop/ui';
import { SimpleCatalogScreen } from '@/components/simple-catalog-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

export default async function TagsPage() {
  const tags = await apiFetch<{ id: string; code: string; nameAr: string; nameEn: string | null }[]>('/api/v1/admin/tags');

  if (tags === null) {
    return <Card className="p-6">تعذر تحميل الوسوم.</Card>;
  }

  return (
    <SimpleCatalogScreen
      title="الوسوم"
      endpoint="/api/admin/tags"
      fields={[
        { key: 'code', label: 'الكود', ltr: true },
        { key: 'nameAr', label: 'الاسم (عربي)' },
        { key: 'nameEn', label: 'الاسم (إنجليزي)', ltr: true }
      ]}
      rows={tags.map((tag) => ({ id: tag.id, code: tag.code, nameAr: tag.nameAr, nameEn: tag.nameEn }))}
    />
  );
}
