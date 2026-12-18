import { Card } from '@shop/ui';
import { MenusScreen } from '@/components/menus-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type MenuItem = {
  id: string | null;
  parentId: string | null;
  labelAr: string;
  labelEn: string | null;
  linkType: string;
  linkTarget: string | null;
  sortOrder: number;
  isActive: boolean;
};

/** T306: the header and footer menus. */
export default async function MenusPage() {
  const [header, footer1, footer2] = await Promise.all([
    apiFetch<MenuItem[]>('/api/v1/admin/menus/header'),
    apiFetch<MenuItem[]>('/api/v1/admin/menus/footer_1'),
    apiFetch<MenuItem[]>('/api/v1/admin/menus/footer_2')
  ]);

  if (header === null) {
    return <Card className="p-6">تعذر تحميل القوائم.</Card>;
  }

  return <MenusScreen menus={{ header, footer_1: footer1 ?? [], footer_2: footer2 ?? [] }} />;
}
