'use client';

import { useState } from 'react';

type Image = { url: string; thumbUrl: string | null; isMain: boolean };

/** 04 §2.6: the main image with the thumbnails beside it, the selected one marked. */
export function ProductGallery({ images, name }: { images: Image[]; name: string }) {
  const [active, setActive] = useState(0);
  const current: Image | undefined = images[active] ?? images[0];

  if (!current) {
    return <div className="aspect-square rounded-lg border border-border bg-white" />;
  }

  return (
    <div className="flex flex-col gap-2">
      <div className="aspect-square overflow-hidden rounded-lg border border-border bg-white">
        {/* eslint-disable-next-line */}
        <img src={current.url} alt={name} className="h-full w-full object-contain" />
      </div>

      {images.length > 1 ? (
        <div className="flex gap-2 overflow-x-auto">
          {images.map((image, index) => (
            <button
              key={image.url}
              type="button"
              onClick={() => setActive(index)}
              aria-label={`صورة ${index + 1}`}
              aria-pressed={index === active}
              className={`h-16 w-16 shrink-0 overflow-hidden rounded-md border bg-white ${index === active ? 'border-brand-600' : 'border-border'}`}
            >
              {/* eslint-disable-next-line */}
              <img src={image.thumbUrl ?? image.url} alt="" className="h-full w-full object-contain" />
            </button>
          ))}
        </div>
      ) : null}
    </div>
  );
}
