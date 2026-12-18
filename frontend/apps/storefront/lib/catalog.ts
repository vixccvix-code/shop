import { apiBaseUrl } from './api-base-url';

export type CategoryNode = {
  id: string;
  parentId: string | null;
  nameAr: string;
  nameEn: string | null;
  slug: string;
  imageUrl: string | null;
  icon: string | null;
  sortOrder: number;
  children: CategoryNode[];
};

/** 08's public tree. A failure gives an empty menu rather than a broken page (11 §5.6's spirit). */
export async function fetchCategoryTree(): Promise<CategoryNode[]> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/categories/tree`, { next: { revalidate: 60, tags: ['catalog'] } });

    return response.ok ? ((await response.json()) as CategoryNode[]) : [];
  } catch {
    return [];
  }
}

export type MenuNode = {
  id: string;
  parentId: string | null;
  labelAr: string;
  linkType: string;
  linkTarget: string | null;
  children: MenuNode[];
};

/** 08 line 17: the header and footer trees the admin edits (T306). */
export async function fetchMenu(code: string): Promise<MenuNode[]> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/menus/${code}`, { next: { revalidate: 60, tags: ['menus'] } });

    return response.ok ? ((await response.json()) as MenuNode[]) : [];
  } catch {
    return [];
  }
}

/** The admin stores a link type and a target; this turns that pair into a URL. */
export function menuHref(item: MenuNode): string {
  const target = item.linkTarget ?? '';

  switch (item.linkType) {
    case 'category':
      return `/c/${target}`;
    case 'product':
      return `/p/${target}`;
    case 'page':
      return `/p/${target}`;
    case 'brand':
      return `/search?q=${encodeURIComponent(target)}`;
    case 'url':
      return target || '#';
    default:
      return '#';
  }
}

/** T504: the contact block the footer shows, read from the settings table the admin writes. */
export type ContactBlock = { phone: string | null; whatsApp: string | null; email: string | null; address: string | null; workingHours: string | null };

export async function fetchContact(): Promise<ContactBlock> {
  const empty: ContactBlock = { phone: null, whatsApp: null, email: null, address: null, workingHours: null };

  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/settings/contact`, { next: { revalidate: 60, tags: ['settings'] } });

    if (!response.ok) {
      return empty;
    }

    return (await response.json()) as ContactBlock;
  } catch {
    // A footer without a phone number is worse than a footer that waits, but it is not worth a blank page.
    return empty;
  }
}
