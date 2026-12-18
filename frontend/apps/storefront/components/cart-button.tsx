'use client';

import { useCart } from './cart-provider';

/** The header's cart: opens the drawer and shows how many items are in it. */
export function CartButton() {
  const { count, setOpen } = useCart();

  return (
    <button type="button" onClick={() => setOpen(true)} className="flex items-center gap-1 hover:text-brand-600">
      السلة
      <span className="rounded-full bg-brand-600 px-1.5 text-[10px] font-semibold text-white">{count}</span>
    </button>
  );
}
