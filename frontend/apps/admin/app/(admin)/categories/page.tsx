import { Card } from '@shop/ui';
import Link from 'next/link';
import { CategoriesScreen } from '@/components/categories-screen';
import { apiFetch, type CategoryNode } from '@/lib/api';

export const dynamic = 'force-dynamic';

/** 05 §4.3: the category tree and its editor. */
export default async function CategoriesPage() {
  const tree = await apiFetch<CategoryNode[]>('/api/v1/admin/categories');

  if (tree === null) {
    return (
      <Card className="p-6">
        <p className="text-content-primary">تعذر تحميل الأقسام.</p>
        <Link href="/" className="mt-2 inline-block text-sm text-brand-600">
          رجوع
        </Link>
      </Card>
    );
  }

  return <CategoriesScreen tree={tree} />;
}
