'use client';

import { useEffect, useMemo, useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import { cn } from '@shop/ui';
import { SearchIcon } from './icons';
import { allNavItems } from './nav';

/**
 * 05 §1: the topbar search opens with ⌘K / Ctrl+K and jumps between screens. It searches the shell's
 * own navigation for now; product, order and customer search arrives with those screens.
 */
export function CommandPalette() {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [activeIndex, setActiveIndex] = useState(0);
  const inputRef = useRef<HTMLInputElement>(null);

  const results = useMemo(() => {
    const term = query.trim();

    return term.length === 0
      ? allNavItems
      : allNavItems.filter((item) => item.label.includes(term) || item.href.includes(term.toLowerCase()));
  }, [query]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        setOpen((current) => !current);
      }

      if (event.key === 'Escape') {
        setOpen(false);
      }
    };

    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  useEffect(() => {
    if (open) {
      setQuery('');
      setActiveIndex(0);
      // The dialog mounts before the input exists, so focus waits a frame.
      requestAnimationFrame(() => inputRef.current?.focus());
    }
  }, [open]);

  if (!open) {
    return (
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="flex items-center gap-2 rounded-md border border-border bg-page px-3 py-1.5 text-sm text-content-muted hover:bg-subtle"
        aria-label="بحث عام"
      >
        <SearchIcon width={16} height={16} />
        <span className="hidden sm:inline">بحث…</span>
        <kbd dir="ltr" className="hidden rounded border border-border bg-surface px-1 text-xs sm:inline">⌘K</kbd>
      </button>
    );
  }

  const go = (href: string) => {
    setOpen(false);
    router.push(href);
  };

  return (
    <div className="fixed inset-0 z-modal flex items-start justify-center bg-neutral-900/40 p-6" role="dialog" aria-modal="true" aria-label="البحث العام">
      <div className="w-full max-w-lg rounded-lg border border-border bg-surface shadow-e3">
        <div className="flex items-center gap-2 border-b border-border px-3 py-2">
          <SearchIcon className="text-content-muted" width={18} height={18} />
          <input
            ref={inputRef}
            value={query}
            onChange={(event) => {
              setQuery(event.target.value);
              setActiveIndex(0);
            }}
            onKeyDown={(event) => {
              if (event.key === 'ArrowDown') {
                event.preventDefault();
                setActiveIndex((index) => Math.min(index + 1, results.length - 1));
              }

              if (event.key === 'ArrowUp') {
                event.preventDefault();
                setActiveIndex((index) => Math.max(index - 1, 0));
              }

              if (event.key === 'Enter' && results[activeIndex]) {
                go(results[activeIndex].href);
              }
            }}
            placeholder="ابحث عن صفحة…"
            className="w-full bg-transparent py-1 text-base text-content-primary outline-none placeholder:text-content-muted"
          />
        </div>

        <ul className="max-h-80 overflow-y-auto p-2">
          {results.length === 0 ? (
            <li className="px-2 py-3 text-sm text-content-muted">لا نتائج</li>
          ) : (
            results.map((item, index) => (
              <li key={item.href}>
                <button
                  type="button"
                  onMouseEnter={() => setActiveIndex(index)}
                  onClick={() => go(item.href)}
                  className={cn(
                    'flex w-full items-center gap-2 rounded-md px-2 py-2 text-right text-sm',
                    index === activeIndex ? 'bg-brand-50 text-brand-700' : 'text-content-secondary'
                  )}
                >
                  <item.Icon width={18} height={18} />
                  {item.label}
                </button>
              </li>
            ))
          )}
        </ul>
      </div>
    </div>
  );
}
