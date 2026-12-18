import type { MetadataRoute } from 'next';
import { fetchCategoryTree } from '@/lib/catalog';
import { fetchProducts } from '@/lib/products';

const baseUrl = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

type Tree = Awaited<ReturnType<typeof fetchCategoryTree>>;

function flatten(nodes: Tree): Tree {
  return nodes.flatMap((node) => [node, ...flatten(node.children)]);
}

/**
 * T208: the pages worth indexing — the home page, the static pages, every category and every published
 * product. Products are read a page at a time because the list is paged, and the loop stops when a page
 * comes back short.
 */
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const [tree] = await Promise.all([fetchCategoryTree()]);
  const categories = flatten(tree);

  const entries: MetadataRoute.Sitemap = [
    { url: baseUrl, changeFrequency: 'daily', priority: 1 },
    ...['shipping', 'returns'].map((slug) => ({
      url: `${baseUrl}/p/${slug}`,
      changeFrequency: 'monthly' as const,
      priority: 0.3
    })),
    ...categories.map((category) => ({
      url: `${baseUrl}/c/${category.slug}`,
      changeFrequency: 'daily' as const,
      priority: 0.8
    }))
  ];

  const pageSize = 100;

  for (let page = 1; page <= 20; page++) {
    const result = await fetchProducts({ page: String(page), pageSize: String(pageSize) });

    entries.push(
      ...result.items.map((product) => ({
        url: `${baseUrl}/p/${product.slug}`,
        changeFrequency: 'weekly' as const,
        priority: 0.6
      }))
    );

    if (result.items.length < pageSize) {
      break;
    }
  }

  return entries;
}
