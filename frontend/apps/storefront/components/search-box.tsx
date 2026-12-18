'use client';

import Link from 'next/link';
import { useEffect, useRef, useState } from 'react';

type Suggestion = { type: 'product' | 'category' | 'brand'; label: string; slug: string };

const TYPE_LABEL: Record<Suggestion['type'], string> = {
  product: 'منتج',
  category: 'قسم',
  brand: 'براند'
};

function hrefFor(suggestion: Suggestion): string {
  if (suggestion.type === 'product') return `/p/${suggestion.slug}`;
  if (suggestion.type === 'category') return `/c/${suggestion.slug}`;
  return `/search?q=${encodeURIComponent(suggestion.label)}`;
}

/**
 * T207's autocomplete: the same /search/suggest endpoint the API exposes, debounced so a fast typist does
 * not send a request per keystroke, and closed on blur or Escape.
 */
export function SearchBox({ placeholder, compact = false }: { placeholder: string; compact?: boolean }) {
  const [term, setTerm] = useState('');
  const [suggestions, setSuggestions] = useState<Suggestion[]>([]);
  const [open, setOpen] = useState(false);
  const container = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (term.trim().length < 2) {
      setSuggestions([]);
      return;
    }

    const controller = new AbortController();
    const timer = setTimeout(async () => {
      try {
        const response = await fetch(
          `${process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080'}/api/v1/search/suggest?q=${encodeURIComponent(term.trim())}`,
          { signal: controller.signal }
        );

        if (response.ok) {
          const body = (await response.json()) as { items: Suggestion[] };
          setSuggestions(body.items);
          setOpen(true);
        }
      } catch {
        // A failed suggestion is not worth telling the shopper about; the form still submits.
      }
    }, 250);

    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [term]);

  return (
    <div ref={container} className="relative w-full">
      <form action="/search" className={`flex items-center gap-2 rounded-full border border-border bg-page px-4 ${compact ? 'py-1.5' : 'py-2'}`}>
        <span aria-hidden className="text-content-muted">⌕</span>
        <input
          name="q"
          value={term}
          onChange={(event) => setTerm(event.target.value)}
          onFocus={() => suggestions.length > 0 && setOpen(true)}
          onBlur={() => setTimeout(() => setOpen(false), 150)}
          onKeyDown={(event) => event.key === 'Escape' && setOpen(false)}
          placeholder={placeholder}
          autoComplete="off"
          className="w-full bg-transparent text-sm outline-none placeholder:text-content-muted"
        />
      </form>

      {open && suggestions.length > 0 ? (
        <ul className="absolute inset-x-0 top-full z-40 mt-1 w-full overflow-hidden rounded-lg border border-border bg-surface shadow-e2">
          {suggestions.map((suggestion) => (
            <li key={`${suggestion.type}-${suggestion.slug}-${suggestion.label}`}>
              <Link
                href={hrefFor(suggestion)}
                onClick={() => setOpen(false)}
                className="flex items-center justify-between px-3 py-2 text-sm hover:bg-brand-50"
              >
                <span className="text-content-primary">{suggestion.label}</span>
                <span className="text-[11px] text-content-muted">{TYPE_LABEL[suggestion.type]}</span>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}
