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
