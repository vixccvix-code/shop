'use client';

/** The one interactive thing on the print page, and it is hidden when the page is printed. */
export function PrintButton() {
  return (
    <button type="button" onClick={() => window.print()} className="rounded-md bg-brand-600 px-4 py-2 text-sm font-semibold text-white">
      طباعة
    </button>
  );
}
