import type { ProductDetail } from './products';

/** T208: the JSON-LD shapes search engines read, built from the same data the page renders. */
export function productJsonLd(product: ProductDetail, baseUrl: string) {
  return {
    '@context': 'https://schema.org',
    '@type': 'Product',
    name: product.nameAr,
    sku: product.sku,
    description: product.shortDescAr ?? product.descriptionAr ?? undefined,
    image: product.images.map((image) => (image.url.startsWith('http') ? image.url : `${baseUrl}${image.url}`)),
    brand: product.brandNameAr ? { '@type': 'Brand', name: product.brandNameAr } : undefined,
    offers: {
      '@type': 'Offer',
      price: product.salePrice,
      priceCurrency: 'EGP',
      availability: product.inStock ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock',
      url: `${baseUrl}/p/${product.slug}`
    }
  };
}

export function breadcrumbJsonLd(trail: { name: string; url: string }[]) {
  return {
    '@context': 'https://schema.org',
    '@type': 'BreadcrumbList',
    itemListElement: trail.map((crumb, index) => ({
      '@type': 'ListItem',
      position: index + 1,
      name: crumb.name,
      item: crumb.url
    }))
  };
}

export function organizationJsonLd(storeName: string, baseUrl: string, logoUrl: string | null) {
  return {
    '@context': 'https://schema.org',
    '@type': 'Organization',
    name: storeName,
    url: baseUrl,
    logo: logoUrl ?? undefined
  };
}
