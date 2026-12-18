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

/** 04 §2.2: two banners of the same height side by side, a horizontal slider on a phone. */
export function PromoBannerRow({ banners }: { banners: HomeBanner[] }) {
  if (banners.length === 0) {
    return null;
  }

  return (
    <section className="flex snap-x gap-3 overflow-x-auto pb-1">
      {banners.map((banner) => (
        <a
          key={banner.id}
          href={banner.linkTarget ?? '#'}
          className="relative flex h-56 w-full min-w-[260px] flex-1 items-center overflow-hidden rounded-xl p-5"
          style={{ background: TOKEN_BACKGROUND[banner.bgToken] ?? TOKEN_BACKGROUND.brand_soft }}
        >
          <div className="relative z-10 flex flex-col gap-1">
            <h3 className="text-base font-bold text-content-primary">{banner.titleAr}</h3>
            {banner.subtitleAr ? <p className="text-xs text-content-secondary">{banner.subtitleAr}</p> : null}
            {banner.badgeTextAr ? (
              <span className="mt-1 w-fit rounded-sm bg-danger-600 px-2 py-0.5 text-[11px] font-semibold text-white">
                {banner.badgeTextAr}
              </span>
            ) : null}
          </div>
          {/* eslint-disable-next-line */}
          <img src={banner.imageDesktopUrl} alt="" loading="lazy" decoding="async" className="absolute inset-y-0 end-0 h-full w-1/2 object-cover opacity-70" />
        </a>
      ))}
    </section>
  );
}

/** 04 §2.1's campaign slot: one wide banner with its text over the image. */
export function CampaignBanner({ banner }: { banner: HomeBanner }) {
  return (
    <a
      href={banner.linkTarget ?? '#'}
      className="relative flex h-64 items-center overflow-hidden rounded-xl p-6"
      style={{ background: TOKEN_BACKGROUND[banner.bgToken] ?? TOKEN_BACKGROUND.brand_soft }}
    >
      <div className="relative z-10 flex flex-col gap-1">
        <h3 className="text-lg font-bold text-content-primary">{banner.titleAr}</h3>
        {banner.subtitleAr ? <p className="text-sm text-content-secondary">{banner.subtitleAr}</p> : null}
        {banner.buttonTextAr ? (
          <span className="mt-2 w-fit rounded-md bg-brand-600 px-4 py-1.5 text-sm text-white">{banner.buttonTextAr}</span>
        ) : null}
      </div>
      {/* eslint-disable-next-line */}
      <img src={banner.imageDesktopUrl} alt="" loading="lazy" decoding="async" className="absolute inset-y-0 end-0 h-full w-2/3 object-cover opacity-60" />
    </a>
  );
}
