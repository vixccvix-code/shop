import { Card } from '@shop/ui';
import { BannersScreen } from '@/components/banners-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type BannerInput = {
  titleAr: string;
  titleEn: string;
  subtitleAr: string;
  subtitleEn: string;
  buttonTextAr: string;
  buttonTextEn: string;
  imageDesktopUrl: string;
  imageMobileUrl: string;
  bgToken: string;
  badgeTextAr: string;
  badgeTextEn: string;
  badgeToken: string;
  placement: string;
  linkType: string;
  linkTarget: string;
  sortOrder: number;
  startsAt: string | null;
  endsAt: string | null;
  isActive: boolean;
};

/** T302: the banners screen. */
export default async function BannersPage() {
  const banners = await apiFetch<{ id: string; banner: BannerInput }[]>('/api/v1/admin/banners');

  if (banners === null) {
    return <Card className="p-6">تعذر تحميل البانرات.</Card>;
  }

  return <BannersScreen banners={banners} />;
}
