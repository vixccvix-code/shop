import Link from 'next/link';
import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { PriceTag, ProductCarousel } from '@shop/ui';
import { ProductGallery } from '@/components/product-gallery';
import { ProductTabs } from '@/components/product-tabs';
import { fetchProduct, fetchStaticPage } from '@/lib/products';
import { breadcrumbJsonLd, productJsonLd } from '@/lib/structured-data';

export async function generateMetadata({ params }: { params: Promise<{ slug: string }> }): Promise<Metadata> {
  const { slug } = await params;
  const product = await fetchProduct(slug);

  if (product === null) {
    return { title: 'منتج غير موجود' };
  }

  return {
    title: product.seoTitle ?? product.nameAr,
    description: product.seoDescription ?? product.shortDescAr ?? undefined,
    alternates: { canonical: `/p/${product.slug}` },
    openGraph: {
      title: product.seoTitle ?? product.nameAr,
      description: product.seoDescription ?? product.shortDescAr ?? undefined,
      images: product.images.map((image) => image.url),
      type: 'website'
    }
  };
}

/** 04 §2.6: gallery, the info column, the three tabs, the similar products row and the mobile bar. */
export default async function ProductPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const [product, shipping, returns] = await Promise.all([
    fetchProduct(slug),
    fetchStaticPage('shipping'),
    fetchStaticPage('returns')
  ]);

  if (product === null) {
    notFound();
  }

  const baseUrl = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';
  const jsonLd = [
    productJsonLd(product, baseUrl),
    breadcrumbJsonLd([
      { name: 'الرئيسية', url: baseUrl },
      { name: product.nameAr, url: `${baseUrl}/p/${product.slug}` }
    ])
  ];

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-6 px-4 py-4 pb-24 md:pb-4">
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }} />
      <nav className="flex items-center gap-1 text-xs text-content-secondary">
        <Link href="/" className="hover:text-brand-600">الرئيسية</Link>
        <span aria-hidden>/</span>
        <span className="text-content-primary">{product.nameAr}</span>
      </nav>

      <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
        <ProductGallery images={product.images} name={product.nameAr} />

        <div className="flex flex-col gap-3">
          {product.brandNameAr ? <span className="text-xs text-content-muted">{product.brandNameAr}</span> : null}
          <h1 className="text-xl font-bold text-content-primary">{product.nameAr}</h1>

          {product.shortDescAr ? <p className="text-sm text-content-secondary">{product.shortDescAr}</p> : null}

          <PriceTag price={product.price} salePrice={product.salePrice} discountPercent={product.discountPercent} />

          <p className={`text-sm ${product.inStock ? (product.lowStock ? 'text-warning-600' : 'text-success-600') : 'text-danger-600'}`}>
            {product.inStock ? (product.lowStock ? 'بكميات محدودة' : 'متوفر') : 'نفد'}
          </p>

          <div className="hidden gap-2 md:flex">
            <button
              type="button"
              disabled={!product.inStock}
              className="rounded-md bg-brand-600 px-5 py-2.5 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:bg-neutral-300"
            >
              أضف للسلة
            </button>
            <button type="button" className="rounded-md border border-border px-4 py-2.5 text-sm text-content-secondary">
              أضف للمفضلة
            </button>
          </div>

          <p className="text-xs text-content-muted">كود المنتج: {product.sku}</p>
        </div>
      </div>

      <ProductTabs
        description={product.descriptionAr}
        specifications={product.specifications}
        shipping={shipping}
        returns={returns}
      />

      {product.related.length > 0 ? (
        <ProductCarousel title="منتجات مشابهة" products={product.related} />
      ) : null}

      {/* 04 §2.6: the add bar stays within reach on a phone. */}
      <div className="fixed inset-x-0 bottom-16 z-20 flex items-center gap-3 border-t border-border bg-surface px-4 py-2 md:hidden">
        <PriceTag price={product.price} salePrice={product.salePrice} discountPercent={product.discountPercent} />
        <button
          type="button"
          disabled={!product.inStock}
          className="ms-auto rounded-md bg-brand-600 px-5 py-2 text-sm font-semibold text-white disabled:bg-neutral-300"
        >
          أضف للسلة
        </button>
      </div>
    </main>
  );
}
