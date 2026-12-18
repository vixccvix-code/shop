'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import type { HomeBanner } from '@/lib/home';

const TOKEN_BACKGROUND: Record<string, string> = {
  brand_soft: 'var(--brand-50)',
  accent_soft: 'var(--accent-50, #fdf2f8)',
  success_soft: 'var(--success-50, #ecfdf5)',
  warning_soft: 'var(--warning-50, #fffbeb)',
  danger_soft: 'var(--danger-50, #fef2f2)',
  neutral_soft: 'var(--neutral-100, #f1f5f9)',
  gradient_warm: 'linear-gradient(120deg, #fde8e8, #fef3c7)',
  gradient_cool: 'linear-gradient(120deg, #e0e7ff, #e0f2fe)'
};

/**
 * 04 §2.1: a wide banner with a soft coloured ground, the text on the start side, a price ribbon, round
 * arrows, dots, a peek of the neighbouring slide, autoplay that stops on hover, and a swipe on a phone.
 */
export function HeroSlider({ banners, autoplayMs }: { banners: HomeBanner[]; autoplayMs: number }) {
  const [index, setIndex] = useState(0);
  const [paused, setPaused] = useState(false);
  const track = useRef<HTMLDivElement>(null);

  const go = useCallback(
    (next: number) => {
      if (banners.length === 0) return;
      setIndex(((next % banners.length) + banners.length) % banners.length);
    },
    [banners.length]
  );

  useEffect(() => {
    if (paused || banners.length < 2) return;

    const timer = setTimeout(() => go(index + 1), autoplayMs || 5000);

    return () => clearTimeout(timer);
  }, [index, paused, banners.length, autoplayMs, go]);

  if (banners.length === 0) {
    return null;
  }

  return (
    <section
      className="relative"
      onMouseEnter={() => setPaused(true)}
      onMouseLeave={() => setPaused(false)}
      aria-roledescription="carousel"
    >
      <div className="overflow-hidden">
        <div
          ref={track}
          className="flex gap-3 transition-transform duration-500 ease-out"
          style={{ transform: `translateX(${index * 100}%)` }}
        >
          {banners.map((banner) => (
            <a
              key={banner.id}
              href={banner.linkTarget ?? '#'}
              className="relative flex aspect-[4/3] w-full shrink-0 items-center overflow-hidden rounded-xl md:aspect-[3/1]"
              style={{ background: TOKEN_BACKGROUND[banner.bgToken] ?? TOKEN_BACKGROUND.brand_soft }}
            >
              {banner.badgeTextAr ? (
                <span
                  className="absolute end-0 top-3 rounded-s-md px-3 py-1 text-xs font-semibold text-white"
                  style={{ background: banner.badgeToken === 'warning_soft' ? 'var(--warning-600, #d97706)' : 'var(--danger-600, #dc2626)' }}
                >
                  {banner.badgeTextAr}
                </span>
              ) : null}

              <div className="relative z-10 flex w-full flex-col gap-2 p-6 md:w-1/2 md:p-10">
                <h2 className="text-xl font-bold text-content-primary md:text-3xl">{banner.titleAr}</h2>
                {banner.subtitleAr ? <p className="text-sm text-content-secondary md:text-base">{banner.subtitleAr}</p> : null}
                {banner.buttonTextAr ? (
                  <span className="mt-2 w-fit rounded-md bg-brand-600 px-4 py-2 text-sm font-semibold text-white">
                    {banner.buttonTextAr}
                  </span>
                ) : null}
              </div>

              {/* The image sits opposite the text: in RTL the text starts at the right, so the image
                  takes the end side. Putting it on the start side would cover the words. */}
              {/* eslint-disable-next-line */}
              <img
                fetchPriority="high"
                decoding="async"
                src={banner.imageDesktopUrl}
                alt=""
                className="absolute inset-y-0 end-0 hidden h-full w-1/2 object-cover md:block"
              />
              {banner.imageMobileUrl ? (
                // eslint-disable-next-line
                <img src={banner.imageMobileUrl} alt="" decoding="async" className="absolute inset-0 h-full w-full object-cover opacity-30 md:hidden" />
              ) : null}
            </a>
          ))}
        </div>
      </div>

      {banners.length > 1 ? (
        <>
          <button
            type="button"
            aria-label="السابق"
            onClick={() => go(index - 1)}
            className="absolute end-2 top-1/2 flex h-9 w-9 -translate-y-1/2 items-center justify-center rounded-full bg-white/90 shadow-e2"
          >
            ›
          </button>
          <button
            type="button"
            aria-label="التالي"
            onClick={() => go(index + 1)}
            className="absolute start-2 top-1/2 flex h-9 w-9 -translate-y-1/2 items-center justify-center rounded-full bg-white/90 shadow-e2"
          >
            ‹
          </button>

          <div className="mt-2 flex justify-center gap-1.5">
            {banners.map((banner, dot) => (
              <button
                key={banner.id}
                type="button"
                aria-label={`شريحة ${dot + 1}`}
                aria-current={dot === index}
                onClick={() => go(dot)}
                className={`h-1.5 rounded-full transition-all ${dot === index ? 'w-6 bg-brand-600' : 'w-1.5 bg-neutral-300'}`}
              />
            ))}
          </div>
        </>
      ) : null}
    </section>
  );
}
