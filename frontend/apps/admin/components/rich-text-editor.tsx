'use client';

import { useEffect, useRef } from 'react';
import { Button } from '@shop/ui';

/**
 * 05 §4.2 asks for a rich text description. This is a small contentEditable editor with the four
 * controls an admin actually uses for a product description, and no dependency: the HTML it produces
 * is what 07 stores in products.description_ar.
 *
 * The browser's editing commands are the deprecated execCommand family, which is the only
 * zero-dependency option in 2026 and is still supported everywhere. If the storefront ever needs a
 * stricter HTML contract than bold/italic/underline/lists, this is the piece to replace with a real
 * editor, and that is a dependency decision rather than a bug fix.
 */
export function RichTextEditor({ value, onChange }: { value: string; onChange: (html: string) => void }) {
  const ref = useRef<HTMLDivElement>(null);

  // The element is uncontrolled on purpose: React re-rendering its children would move the caret,
  // so the initial value is written once on mount and the browser owns the content after that.
  useEffect(() => {
    if (ref.current && ref.current.innerHTML !== value) {
      ref.current.innerHTML = value;
    }
  }, []);

  const run = (command: string) => {
    ref.current?.focus();
    document.execCommand(command, false);
    onChange(ref.current?.innerHTML ?? '');
  };

  return (
    <div className="rounded-md border border-border bg-surface">
      <div className="flex items-center gap-1 border-b border-border p-1">
        <Button size="sm" variant="ghost" onClick={() => run('bold')} aria-label="عريض">
          <span className="font-bold">B</span>
        </Button>
        <Button size="sm" variant="ghost" onClick={() => run('italic')} aria-label="مائل">
          <span className="italic">I</span>
        </Button>
        <Button size="sm" variant="ghost" onClick={() => run('underline')} aria-label="تحته خط">
          <span className="underline">U</span>
        </Button>
        <Button size="sm" variant="ghost" onClick={() => run('insertUnorderedList')} aria-label="قائمة نقطية">
          ••
        </Button>
        <Button size="sm" variant="ghost" onClick={() => run('removeFormat')} aria-label="إزالة التنسيق">
          ✕
        </Button>
      </div>

      <div
        ref={ref}
        contentEditable
        dir="rtl"
        role="textbox"
        aria-multiline="true"
        aria-label="وصف المنتج"
        onInput={(event) => onChange(event.currentTarget.innerHTML)}
        onBlur={(event) => onChange(event.currentTarget.innerHTML)}
        className="min-h-[8rem] p-2 text-sm text-content-primary outline-none"
      />
    </div>
  );
}
