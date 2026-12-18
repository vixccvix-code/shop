import { cookies } from 'next/headers';
import { apiBaseUrl } from './api-base-url';
import { SESSION_COOKIE } from './session';

/**
 * The admin's server-side call into the API. The access token lives in an httpOnly cookie, so a
 * server component can authenticate without the browser ever seeing the token.
 */
export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T | null> {
  const token = (await cookies()).get(SESSION_COOKIE)?.value;

  if (!token) {
    return null;
  }

  try {
    const response = await fetch(`${apiBaseUrl}${path}`, {
      ...init,
      headers: {
        ...(init?.headers ?? {}),
        authorization: `Bearer ${token}`,
        'content-type': 'application/json'
      },
      cache: 'no-store'
    });

    if (!response.ok) {
      return null;
    }

    return (await response.json()) as T;
  } catch {
    // The API being unreachable is a null answer the screen can show, not a crash.
    return null;
  }
}

export async function apiPost<T>(path: string, body: unknown): Promise<T | null> {
  const token = (await cookies()).get(SESSION_COOKIE)?.value;

  if (!token) {
    return null;
  }

  try {
    const response = await fetch(`${apiBaseUrl}${path}`, {
      method: 'POST',
      headers: { authorization: `Bearer ${token}`, 'content-type': 'application/json' },
      body: JSON.stringify(body),
      cache: 'no-store'
    });

    return response.ok ? ((await response.json()) as T) : null;
  } catch {
    return null;
  }
}

export type Paged<T> = { items: T[]; page: number; pageSize: number; total: number; totalPages: number };

export type ProductRow = {
  id: string;
  sku: string;
  nameAr: string;
  nameEn: string | null;
  slug: string;
  price: number;
  salePrice: number;
  discountPercent: number;
  stockQty: number;
  lowStockThreshold: number;
  status: 'Draft' | 'Published' | string;
  isFeatured: boolean;
  salesCount: number;
  createdAt: string;
};

export type CategoryNode = {
  id: string;
  parentId: string | null;
  nameAr: string;
  nameEn: string | null;
  slug: string;
  imageUrl: string | null;
  icon: string | null;
  sortOrder: number;
  showInMenu: boolean;
  isActive: boolean;
  children: CategoryNode[];
};

export type BrandRow = { id: string; nameAr: string; slug: string };
