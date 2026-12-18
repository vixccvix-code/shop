'use client';

import Link from 'next/link';
import { useState } from 'react';
import type { CategoryNode } from '@/lib/catalog';

/**
 * 04 §1.4: a white panel whose first column is the main categories and whose remaining columns are the
 * subcategories as text links under 600-weight headings.
 */
export function MegaMenu({ categories }: { categories: CategoryNode[] }) {
  const [open, setOpen] = useState(false);

  if (categories.length === 0) {
    return null;
  }

  return (
    <div className="relative" onMouseEnter={() => setOpen(true)} onMouseLeave={() => setOpen(false)}>
      <button
        type="button"
        aria-expanded={open}
        onClick={() => setOpen((value) => !value)}
        className="flex items-center gap-2 rounded-md px-3 py-2 text-sm font-semibold text-content-primary hover:bg-brand-50"
      >
        جميع الفئات
        <span aria-hidden className="text-xs">▾</span>
      </button>

      {open ? (
        <div className="absolute start-0 top-full z-40 mt-1 flex w-[900px] max-w-[95vw] gap-6 rounded-lg border border-border bg-surface p-5 shadow-e3">
          <ul className="w-[13rem] shrink-0 border-e border-border pe-4">
            {categories.map((category) => (
              <li key={category.id}>
                <Link href={`/c/${category.slug}`} className="block rounded-sm px-2 py-1.5 text-sm text-content-primary hover:bg-brand-50">
                  {category.nameAr}
                </Link>
              </li>
            ))}
          </ul>

          <div className="grid flex-1 grid-cols-3 gap-5">
            {categories.slice(0, 3).map((category) => (
              <div key={category.id}>
                <p className="mb-2 text-sm font-semibold text-content-primary">{category.nameAr}</p>
                <ul className="flex flex-col gap-1">
                  {category.children.slice(0, 8).map((child) => (
                    <li key={child.id}>
                      <Link href={`/c/${child.slug}`} className="text-sm text-content-secondary hover:text-brand-600">
                        {child.nameAr}
                      </Link>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </div>
      ) : null}
    </div>
  );
}
