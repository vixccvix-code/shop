'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { ChevronIcon } from './icons';
import { allNavItems } from './nav';

/** 05 §1: the breadcrumb starts at the dashboard and names the current screen. */
export function Breadcrumb() {
  const pathname = usePathname();
  const current = allNavItems.find((item) => item.href !== '/' && pathname.startsWith(item.href));

  return (
    <nav aria-label="مسار التنقل" className="flex items-center gap-1 text-sm">
      <Link href="/" className="text-content-secondary hover:text-content-primary">
        لوحة التحكم
      </Link>
      {current ? (
        <>
          <ChevronIcon className="rotate-180 text-content-muted" width={16} height={16} />
          <span className="font-medium text-content-primary">{current.label}</span>
        </>
      ) : null}
    </nav>
  );
}
