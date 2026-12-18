'use client';

/**
 * T401: the cart lives in localStorage, as 08 line 54 says — the client owns it and the server only
 * re-prices it. This module is the one place that reads and writes it, so the drawer, the page and the
 * header badge cannot disagree.
 */
export type CartItem = { productId: string; slug: string; name: string; imageUrl: string | null; qty: number };

const KEY = 'shop.cart.v1';

export function readCart(): CartItem[] {
  if (typeof window === 'undefined') return [];

  try {
    const raw = window.localStorage.getItem(KEY);
    const parsed = raw ? (JSON.parse(raw) as CartItem[]) : [];

    return Array.isArray(parsed) ? parsed.filter((item) => item && typeof item.productId === 'string' && item.qty > 0) : [];
  } catch {
    return [];
  }
}

export function writeCart(items: CartItem[]): void {
  window.localStorage.setItem(KEY, JSON.stringify(items));
  window.dispatchEvent(new CustomEvent('shop:cart-changed', { detail: items }));
}

export function addToCart(item: Omit<CartItem, 'qty'>, qty = 1): CartItem[] {
  const items = readCart();
  const existing = items.find((entry) => entry.productId === item.productId);

  const next = existing
    ? items.map((entry) => (entry.productId === item.productId ? { ...entry, qty: entry.qty + qty } : entry))
    : [...items, { ...item, qty }];

  writeCart(next);

  return next;
}

export function setQty(productId: string, qty: number): CartItem[] {
  const next = qty <= 0 ? readCart().filter((item) => item.productId !== productId) : readCart().map((item) => (item.productId === productId ? { ...item, qty } : item));
  writeCart(next);

  return next;
}

export function removeFromCart(productId: string): CartItem[] {
  const next = readCart().filter((item) => item.productId !== productId);
  writeCart(next);

  return next;
}

export function cartCount(): number {
  return readCart().reduce((total, item) => total + item.qty, 0);
}
