import { apiBaseUrl } from './api-base-url';

export type ProductCard = {
  id: string;
  slug: string;
  name: string;
  brandName: string | null;
  imageUrl: string | null;
  price: number;
  salePrice: number;
  discountPercent: number;
  stockStatus: 'in_stock' | 'low' | 'out';
  badges: string[];
};

export type Facets = {
  brands: { id: string; name: string; count: number }[];
  minPrice: number;
  maxPrice: number;
  total: number;
  onSale: number;
  inStock: number;
};

export type ProductPage = {
  items: ProductCard[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
  facets: Facets;
};

export type CategoryDetail = {
  id: string;
  nameAr: string;
  nameEn: string | null;
  slug: string;
  description: string | null;
  imageUrl: string | null;
  breadcrumb: { name: string; slug: string }[];
  children: { id: string; nameAr: string; slug: string }[];
};

export async function fetchCategory(slug: string): Promise<CategoryDetail | null> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/categories/${slug}`, { next: { revalidate: 60, tags: ['catalog'] } });

    return response.ok ? ((await response.json()) as CategoryDetail) : null;
  } catch {
    return null;
  }
}

/** 08's list, with the query the page received passed straight through. */
export async function fetchProducts(search: Record<string, string | string[] | undefined>): Promise<ProductPage> {
  const params = new URLSearchParams();

  for (const [key, value] of Object.entries(search)) {
    if (typeof value === 'string' && value.length > 0) {
      params.set(key, value);
    }
  }

  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/products?${params.toString()}`, {
      next: { revalidate: 30, tags: ['catalog'] }
    });

    if (!response.ok) {
      return emptyPage();
    }

    return (await response.json()) as ProductPage;
  } catch {
    return emptyPage();
  }
}

function emptyPage(): ProductPage {
  return { items: [], page: 1, pageSize: 24, total: 0, totalPages: 0, facets: { brands: [], minPrice: 0, maxPrice: 0, total: 0, onSale: 0, inStock: 0 } };
}
