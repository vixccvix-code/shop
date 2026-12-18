import { ProductCarousel } from '@shop/ui';
import { CampaignBanner, PromoBannerRow } from '@/components/promo-banner-row';
import { HeroSlider } from '@/components/hero-slider';
import { fetchHome } from '@/lib/home';
import { fetchPublicIdentity } from '@/lib/theme';
import { organizationJsonLd } from '@/lib/structured-data';

/** 04 §2: the homepage draws whatever the builder published, in its order. */
export default async function HomePage() {
  const [identity, sections] = await Promise.all([fetchPublicIdentity(), fetchHome()]);
  const baseUrl = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-6 px-4 py-4">
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{ __html: JSON.stringify(organizationJsonLd(identity.storeName, baseUrl, identity.logoUrl)) }}
      />

      {sections.length === 0 ? (
        <p className="rounded-lg border border-border bg-surface p-6 text-center text-sm text-content-secondary">
          الصفحة الرئيسية قيد الإعداد.
        </p>
      ) : (
        sections.map((section) => {
          switch (section.type) {
            case 'hero_slider':
              return <HeroSlider key={section.id} banners={section.banners} autoplayMs={section.autoplayMs} />;
            case 'promo_banner_row':
              return <PromoBannerRow key={section.id} banners={section.banners} />;
            case 'campaign_banner':
              return section.banners[0] ? <CampaignBanner key={section.id} banner={section.banners[0]} /> : null;
            case 'product_carousel':
              return (
                <ProductCarousel
                  key={section.id}
                  title={section.titleAr ?? ''}
                  seeAllHref={section.seeAllLink ?? undefined}
                  products={section.products}
                />
              );
            case 'html':
              return section.html ? (
                <section key={section.id} className="rounded-lg bg-surface p-4" dangerouslySetInnerHTML={{ __html: section.html }} />
              ) : null;
            default:
              return null;
          }
        })
      )}
    </main>
  );
}
