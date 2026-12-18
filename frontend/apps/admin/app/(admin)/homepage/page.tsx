import { Card } from '@shop/ui';
import { HomepageBuilder } from '@/components/homepage-builder';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Section = {
  id: string;
  section: {
    type: string;
    titleAr: string | null;
    titleEn: string | null;
    seeAllLink: string | null;
    config: string;
    sortOrder: number;
    isVisible: boolean;
    startsAt: string | null;
    endsAt: string | null;
  };
};

type Banner = { id: string; banner: { titleAr: string | null; placement: string } };
type Category = { id: string; nameAr: string };
type Brand = { id: string; nameAr: string };

/** T303: the homepage builder, reading its sections, the banners it can include and the taxonomy it can show. */
export default async function HomepagePage() {
  const [sections, banners, categories, brands] = await Promise.all([
    apiFetch<Section[]>('/api/v1/admin/home/sections'),
    apiFetch<Banner[]>('/api/v1/admin/banners'),
    apiFetch<Category[]>('/api/v1/admin/categories'),
    apiFetch<Brand[]>('/api/v1/admin/brands')
  ]);

  if (sections === null) {
    return <Card className="p-6">تعذر تحميل سيكشنز الصفحة الرئيسية.</Card>;
  }

  return (
    <HomepageBuilder
      sections={sections}
      banners={(banners ?? []).map((item) => ({ id: item.id, title: item.banner.titleAr ?? '', placement: item.banner.placement }))}
      categories={(categories ?? []).map((item) => ({ id: item.id, name: item.nameAr }))}
      brands={(brands ?? []).map((item) => ({ id: item.id, name: item.nameAr }))}
    />
  );
}
