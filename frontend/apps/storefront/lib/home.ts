import { apiBaseUrl } from './api-base-url';
import type { ProductCard } from './products';

export type HomeBanner = {
  id: string;
  titleAr: string | null;
  subtitleAr: string | null;
  buttonTextAr: string | null;
  imageDesktopUrl: string;
  imageMobileUrl: string | null;
  bgToken: string;
  badgeTextAr: string | null;
  badgeToken: string;
  linkType: string;
  linkTarget: string | null;
};

export type HomeSection = {
  id: string;
  type: string;
  titleAr: string | null;
  seeAllLink: string | null;
  banners: HomeBanner[];
  products: ProductCard[];
  categoryIds: string[];
  brandIds: string[];
  html: string | null;
  autoplayMs: number;
};

/** 08 line 16: the homepage arrives ready to draw, tagged so a publish can revalidate it. */
export async function fetchHome(): Promise<HomeSection[]> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/home`, { next: { revalidate: 60, tags: ['home'] } });

    return response.ok ? ((await response.json()) as { sections: HomeSection[] }).sections : [];
  } catch {
    return [];
  }
}
