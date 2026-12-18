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

export type ProductSpecification = { labelAr: string; valueAr: string; labelEn: string | null; valueEn: string | null };

export type ProductDetail = {
  id: string;
  sku: string;
  nameAr: string;
  nameEn: string | null;
  slug: string;
  brandNameAr: string | null;
  shortDescAr: string | null;
  descriptionAr: string | null;
  specifications: ProductSpecification[];
  price: number;
  salePrice: number;
  discountPercent: number;
  inStock: boolean;
  lowStock: boolean;
  images: { url: string; thumbUrl: string | null; isMain: boolean }[];
  categoryIds: string[];
  seoTitle: string | null;
  seoDescription: string | null;
  related: ProductCard[];
};

export type StaticPage = { slug: string; titleAr: string; contentAr: string | null };

export async function fetchProduct(slug: string): Promise<ProductDetail | null> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/products/${slug}`, { next: { revalidate: 30, tags: ['catalog'] } });

    return response.ok ? ((await response.json()) as ProductDetail) : null;
  } catch {
    return null;
  }
}

/** 04 §2.6: the third tab is the static pages shipping and returns, not a column on the product. */
export async function fetchStaticPage(slug: string): Promise<StaticPage | null> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/pages/${slug}`, { next: { revalidate: 300, tags: ['pages'] } });

    return response.ok ? ((await response.json()) as StaticPage) : null;
  } catch {
    return null;
  }
}
