'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';

/** 04 §1.5: home, categories, wishlist, cart, account — mobile only. */
const ITEMS = [
  { href: '/', label: 'الرئيسية', icon: '⌂' },
  { href: '/c', label: 'الأقسام', icon: '▤' },
  { href: '/wishlist', label: 'المفضلة', icon: '♡' },
  { href: '/cart', label: 'السلة', icon: '🛒' },
  { href: '/account', label: 'حسابي', icon: '☺' }
];

export function BottomNav() {
  const pathname = usePathname();

  return (
    <nav className="fixed inset-x-0 bottom-0 z-30 flex border-t border-border bg-surface md:hidden">
      {ITEMS.map((item) => {
        const active = item.href === '/' ? pathname === '/' : pathname.startsWith(item.href);

        return (
          <Link
            key={item.href}
            href={item.href}
            className={`flex flex-1 flex-col items-center gap-0.5 py-2 text-[11px] ${active ? 'text-brand-600' : 'text-content-secondary'}`}
          >
            <span aria-hidden className="text-base">{item.icon}</span>
            {item.label}
          </Link>
        );
      })}
    </nav>
  );
}
