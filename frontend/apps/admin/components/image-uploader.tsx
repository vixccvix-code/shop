'use client';

import { useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button, Card } from '@shop/ui';
import type { ProductImageRow } from './product-form';

/**
 * 05 §4.2's image card: a drop zone, drag reordering and a star for the main image. The native file
 * input is never shown — it is hidden and driven by the drop zone and the button, so the browser's
 * English "No file chosen" never appears inside an Arabic screen.
 */
export function ImageUploader({ productId, images }: { productId: string; images: ProductImageRow[] }) {
  const router = useRouter();
  const inputRef = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [dragging, setDragging] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [order, setOrder] = useState<ProductImageRow[] | null>(null);

  const current = order ?? images;

  const upload = async (files: FileList | null) => {
    if (!files || files.length === 0) return;

    setBusy(true);
    setError(null);

    for (const file of Array.from(files)) {
      const form = new FormData();
      form.append('file', file);
      const response = await fetch(`/api/admin/products/${productId}/images`, { method: 'POST', body: form }).catch(() => null);

      if (!response?.ok) {
        setError('image.upload_failed');
      }
    }

    setBusy(false);
    router.refresh();
  };

  const persistOrder = async (next: ProductImageRow[]) => {
    setOrder(next);
    await fetch(`/api/admin/products/${productId}/images/order`, {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ imageIds: next.map((image) => image.id) })
    }).catch(() => null);
    router.refresh();
  };

  const move = (from: number, to: number) => {
    if (to < 0 || to >= current.length || from === to) return;

    const next = [...current];
    const [moved] = next.splice(from, 1);
    next.splice(to, 0, moved!);
    void persistOrder(next);
  };

  const setMain = async (imageId: string) => {
    await fetch(`/api/admin/products/${productId}/images/${imageId}/main`, { method: 'PUT' }).catch(() => null);
    setOrder(null);
    router.refresh();
  };

  return (
    <Card className="p-4">
      <div
        onDragOver={(event) => {
          event.preventDefault();
          setDragging(true);
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={(event) => {
          event.preventDefault();
          setDragging(false);
          void upload(event.dataTransfer.files);
        }}
        className={
          dragging
            ? 'mb-3 flex flex-col items-center gap-2 rounded-md border-2 border-dashed border-brand-600 bg-brand-50 p-4 text-center'
            : 'mb-3 flex flex-col items-center gap-2 rounded-md border-2 border-dashed border-border bg-page p-4 text-center'
        }
      >
        <p className="text-sm text-content-secondary">اسحب الصور هنا أو</p>
        <Button size="sm" variant="secondary" loading={busy} onClick={() => inputRef.current?.click()}>
          اختر صورًا
        </Button>
        <p className="text-xs text-content-muted">PNG أو JPG. تُحوَّل تلقائيًا إلى WebP بثلاثة مقاسات.</p>
        <input
          ref={inputRef}
          type="file"
          accept="image/*"
          multiple
          className="hidden"
          onChange={(event) => upload(event.target.files)}
        />
      </div>

      {error ? <p className="mb-2 text-sm text-danger-600">{error}</p> : null}

      {current.length === 0 ? (
        <p className="text-sm text-content-muted">لا صور بعد. الصورة الأولى تصبح الرئيسية تلقائيًا.</p>
      ) : (
        <ul className="grid grid-cols-2 gap-2 sm:grid-cols-3">
          {current.map((image, index) => (
            <li
              key={image.id}
              draggable
              onDragStart={(event) => event.dataTransfer.setData('text/plain', String(index))}
              onDrop={(event) => {
                event.preventDefault();
                event.stopPropagation();
                move(Number(event.dataTransfer.getData('text/plain')), index);
              }}
              className="relative rounded-md border border-border bg-page p-1"
            >
              {/* eslint-disable-next-line */}
              <img src={image.thumbUrl ?? image.url} alt="" className="h-20 w-full rounded-sm object-cover" />
              <div className="mt-1 flex items-center justify-between">
                <button
                  type="button"
                  onClick={() => setMain(image.id)}
                  aria-label="تعيين كصورة رئيسية"
                  title="تعيين كصورة رئيسية"
                  className={image.isMain ? 'text-warning-600' : 'text-content-muted hover:text-warning-600'}
                >
                  {image.isMain ? '★' : '☆'}
                </button>
                <span className="flex items-center gap-1">
                  <button type="button" onClick={() => move(index, index - 1)} disabled={index === 0} aria-label="تحريك" className="text-content-muted disabled:opacity-40">
                    ›
                  </button>
                  <button
                    type="button"
                    onClick={() => move(index, index + 1)}
                    disabled={index === current.length - 1}
                    aria-label="تحريك"
                    className="text-content-muted disabled:opacity-40"
                  >
                    ‹
                  </button>
                </span>
              </div>
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
