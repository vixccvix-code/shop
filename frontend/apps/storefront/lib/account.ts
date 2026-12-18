import { cookies } from 'next/headers';
import { apiBaseUrl } from './api-base-url';

export const SESSION_COOKIE = 'shop_customer';

export type Profile = { id: string; userName: string; email: string | null; phone: string | null; emailConfirmed: boolean; createdAt: string };
export type Address = { id: string; label: string | null; fullName: string; phone: string; city: string; area: string | null; addressLine: string; isDefault: boolean };
export type WishlistItem = { productId: string; slug: string; nameAr: string; imageUrl: string | null; price: number; salePrice: number; inStock: boolean };
export type MyOrder = { orderNumber: string; status: string; total: number; currency: string; createdAt: string; itemCount: number };

/** Reads one of the account's own endpoints with the session cookie, or null when there is no session. */
export async function accountFetch<T>(path: string): Promise<T | null> {
  const token = (await cookies()).get(SESSION_COOKIE)?.value;

  if (!token) {
    return null;
  }

  const response = await fetch(`${apiBaseUrl}/api/v1${path}`, {
    headers: { authorization: `Bearer ${token}` },
    cache: 'no-store'
  }).catch(() => null);

  return response?.ok ? ((await response.json()) as T) : null;
}

export async function hasSession(): Promise<boolean> {
  return Boolean((await cookies()).get(SESSION_COOKIE)?.value);
}
