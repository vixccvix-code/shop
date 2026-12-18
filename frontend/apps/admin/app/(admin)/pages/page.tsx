import { Card } from '@shop/ui';
import { PagesScreen } from '@/components/pages-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Page = { id: string; slug: string; titleAr: string; titleEn: string | null; contentAr: string | null; contentEn: string | null; isPublished: boolean; updatedAt: string };

/** T504: the static pages screen. */
export default async function PagesPage() {
  const pages = await apiFetch<Page[]>('/api/v1/admin/pages');

  if (pages === null) {
    return <Card className="p-6">تعذر تحميل الصفحات.</Card>;
  }

  return <PagesScreen pages={pages} />;
}
