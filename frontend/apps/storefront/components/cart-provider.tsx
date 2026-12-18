'use client';

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { addToCart, cartCount, readCart, removeFromCart, setQty as setQuantity, type CartItem } from '@/lib/cart';

type CartContextValue = {
  items: CartItem[];
  count: number;
  add: (item: Omit<CartItem, 'qty'>, qty?: number) => void;
  setQty: (productId: string, qty: number) => void;
  remove: (productId: string) => void;
  open: boolean;
  setOpen: (open: boolean) => void;
};

const CartContext = createContext<CartContextValue | null>(null);

/** One provider for the whole storefront, so every cart affordance reads the same state. */
export function CartProvider({ children }: { children: React.ReactNode }) {
  const [items, setItems] = useState<CartItem[]>([]);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    setItems(readCart());

    const onChange = () => setItems(readCart());
    window.addEventListener('shop:cart-changed', onChange);
    window.addEventListener('storage', onChange);

    return () => {
      window.removeEventListener('shop:cart-changed', onChange);
      window.removeEventListener('storage', onChange);
    };
  }, []);

  const add = useCallback((item: Omit<CartItem, 'qty'>, qty = 1) => {
    setItems(addToCart(item, qty));
    setOpen(true);
  }, []);

  const setQty = useCallback((productId: string, qty: number) => setItems(setQuantity(productId, qty)), []);
  const removeItem = useCallback((productId: string) => setItems(removeFromCart(productId)), []);

  const value = useMemo<CartContextValue>(
    () => ({ items, count: items.reduce((total, item) => total + item.qty, 0) || cartCount(), add, setQty, remove: removeItem, open, setOpen }),
    [items, add, setQty, removeItem, open]
  );

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCart(): CartContextValue {
  const context = useContext(CartContext);

  if (context === null) {
    throw new Error('useCart must be used inside CartProvider');
  }

  return context;
}
