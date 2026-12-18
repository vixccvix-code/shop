'use client';

import { useRouter } from 'next/navigation';

const SORTS = [
  { value: 'newest', label: 'الأحدث' },
  { value: 'price_asc', label: 'الأرخص أولًا' },
  { value: 'price_desc', label: 'الأغلى أولًا' },
  { value: 'discount', label: 'أعلى خصم' },
  { value: 'best_selling', label: 'الأكثر مبيعًا' }
];

/** 04 §4: the sort select. A native select, so it works with the keyboard and on mobile. */
export function SortSelect({ value, basePath, params }: { value: string; basePath: string; params: Record<string, string | string[] | undefined> }) {
  const router = useRouter();

  return (
    <label className="flex items-center gap-2 text-sm text-content-secondary">
      ترتيب
      <select
        defaultValue={value}
        onChange={(event) => {
          const next = new URLSearchParams();

          for (const [key, item] of Object.entries(params)) {
            if (typeof item === 'string' && item.length > 0 && key !== 'sort' && key !== 'page') {
              next.set(key, item);
            }
          }

          next.set('sort', event.target.value);
          router.push(`${basePath}?${next.toString()}`);
        }}
        className="rounded-md border border-border bg-surface px-2 py-1 text-sm text-content-primary"
      >
        {SORTS.map((sort) => (
          <option key={sort.value} value={sort.value}>
            {sort.label}
          </option>
        ))}
      </select>
    </label>
  );
}
