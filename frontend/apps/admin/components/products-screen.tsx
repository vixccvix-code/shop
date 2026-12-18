'use client';

import { useState, useTransition } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, DataTable, Input, Switch, formatMoney, type DataTableColumn, type SortDirection } from '@shop/ui';
import type { BrandRow, CategoryNode, Paged, ProductRow } from '@/lib/api';

type Filters = {
  q: string;
  categoryId: string;
  brandId: string;
  status: string;
  stock: string;
  onSale: boolean;
  sort: string;
  page: number;
  pageSize: number;
};

const SORTS: Record<string, { key: string; direction: SortDirection }> = {
  newest: { key: 'createdAt', direction: 'desc' },
  price_asc: { key: 'price', direction: 'asc' },
  price_desc: { key: 'price', direction: 'desc' },
  discount: { key: 'discount', direction: 'desc' },
  best_selling: { key: 'sales', direction: 'desc' }
};

const SORT_FOR: Record<string, string> = {
  'createdAt:desc': 'newest',
  'price:asc': 'price_asc',
  'price:desc': 'price_desc',
  'discount:desc': 'discount',
  'sales:desc': 'best_selling'
};

const flatten = (nodes: CategoryNode[], depth = 0): { id: string; label: string }[] =>
  nodes.flatMap((node) => [
    { id: node.id, label: `${'— '.repeat(depth)}${node.nameAr}` },
    ...flatten(node.children, depth + 1)
  ]);

export function ProductsScreen({
  products,
  categories,
  brands,
  filters
}: {
  products: Paged<ProductRow>;
  categories: CategoryNode[];
  brands: BrandRow[];
  filters: Filters;
}) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const [selected, setSelected] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [percent, setPercent] = useState('10');
  const [stockDraft, setStockDraft] = useState<Record<string, string>>({});
  const [priceDraft, setPriceDraft] = useState<Record<string, string>>({});

  const sort = SORTS[filters.sort] ?? SORTS.newest ?? { key: 'createdAt', direction: 'desc' };

  const navigate = (next: Partial<Filters>) => {
    const merged = { ...filters, ...next };
    const query = new URLSearchParams();
    if (merged.q) query.set('q', merged.q);
    if (merged.categoryId) query.set('categoryId', merged.categoryId);
    if (merged.brandId) query.set('brandId', merged.brandId);
    if (merged.status) query.set('status', merged.status);
    if (merged.stock) query.set('stock', merged.stock);
    if (merged.onSale) query.set('onSale', '1');
    if (merged.sort && merged.sort !== 'newest') query.set('sort', merged.sort);
    if (merged.page > 1) query.set('page', String(merged.page));
    if (merged.pageSize !== 20) query.set('pageSize', String(merged.pageSize));

    startTransition(() => router.push(`/products?${query.toString()}`));
  };

  const call = async (path: string, init: RequestInit) => {
    setBusy(true);
    const response = await fetch(path, {
      ...init,
      headers: { 'content-type': 'application/json', ...(init.headers ?? {}) }
    }).catch(() => null);
    setBusy(false);

    if (response?.ok) {
      router.refresh();
      return true;
    }

    return false;
  };

  const saveStock = async (product: ProductRow) => {
    const raw = stockDraft[product.id];
    if (raw === undefined || raw === '') return;

    const setTo = Number(raw);
    if (!Number.isFinite(setTo) || setTo < 0) return;

    const ok = await call(`/api/admin/inventory/${product.id}`, {
      method: 'PATCH',
      body: JSON.stringify({ setTo, reason: 'manual', note: 'inline edit' })
    });

    if (ok) setStockDraft((draft) => ({ ...draft, [product.id]: '' }));
  };

  const savePrice = async (product: ProductRow) => {
    const raw = priceDraft[product.id];
    if (raw === undefined || raw === '') return;

    const price = Number(raw);
    if (!Number.isFinite(price) || price < 0) return;

    const ok = await call(`/api/admin/products/${product.id}/price`, {
      method: 'PATCH',
      body: JSON.stringify({
        price,
        discount: product.discountPercent > 0 ? { type: 'percent', value: product.discountPercent } : null
      })
    });

    if (ok) setPriceDraft((draft) => ({ ...draft, [product.id]: '' }));
  };

  const toggleStatus = async (product: ProductRow) => {
    await call(`/api/admin/products/${product.id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ status: product.status.toLowerCase() === 'published' ? 'draft' : 'published' })
    });
  };

  const runBulk = async (action: string, payload?: unknown) => {
    const ok = await call('/api/admin/products/bulk', {
      method: 'POST',
      body: JSON.stringify({ ids: selected, action, payload: payload ?? null })
    });

    if (ok) setSelected([]);
  };

  const columns: DataTableColumn<ProductRow>[] = [
    {
      key: 'name',
      header: 'المنتج',
      sortable: false,
      render: (product) => (
        <div className="flex flex-col">
          <a href={`/products/${product.id}`} className="font-medium hover:text-brand-700">
            {product.nameAr}
          </a>
          <span className="text-xs text-content-muted" dir="ltr">
            {product.sku}
          </span>
        </div>
      )
    },
    {
      key: 'price',
      header: 'السعر',
      sortable: true,
      render: (product) => (
        <div className="flex items-center gap-2">
          <Input
            dir="ltr"
            inputMode="decimal"
            aria-label={`سعر ${product.nameAr}`}
            className="h-8 w-[6rem]"
            value={priceDraft[product.id] ?? String(product.price)}
            onChange={(event) => setPriceDraft((draft) => ({ ...draft, [product.id]: event.target.value }))}
            onBlur={() => savePrice(product)}
          />
        </div>
      )
    },
    {
      key: 'salePrice',
      header: 'سعر الخصم',
      sortable: false,
      render: (product) =>
        product.discountPercent > 0 ? (
          <span className="flex items-center gap-2">
            <span className="font-medium text-danger-600">{formatMoney(product.salePrice)}</span>
            <Badge variant="danger">
              <span dir="ltr">-{product.discountPercent}%</span>
            </Badge>
          </span>
        ) : (
          <span className="text-content-muted">—</span>
        )
    },
    {
      key: 'stock',
      header: 'المخزون',
      sortable: false,
      render: (product) => (
        <Input
          dir="ltr"
          inputMode="numeric"
          aria-label={`مخزون ${product.nameAr}`}
          className={product.stockQty <= product.lowStockThreshold ? 'h-8 w-[5rem] border-danger-600' : 'h-8 w-[5rem]'}
          value={stockDraft[product.id] ?? String(product.stockQty)}
          onChange={(event) => setStockDraft((draft) => ({ ...draft, [product.id]: event.target.value }))}
          onBlur={() => saveStock(product)}
        />
      )
    },
    {
      key: 'status',
      header: 'الحالة',
      sortable: false,
      render: (product) => (
        <Switch
          checked={product.status.toLowerCase() === 'published'}
          onCheckedChange={() => toggleStatus(product)}
          ariaLabel={`نشر ${product.nameAr}`}
        />
      )
    }
  ];

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-xl font-semibold text-content-primary">المنتجات</h1>
        <div className="flex items-center gap-2">
          <Button variant="primary" size="sm" onClick={() => router.push('/products/new')}>
            إضافة منتج
          </Button>
        </div>
      </div>

      <Card className="p-3">
        <form
          className="flex flex-wrap items-end gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            const data = new FormData(event.currentTarget);
            navigate({
              q: String(data.get('q') ?? ''),
              categoryId: String(data.get('categoryId') ?? ''),
              brandId: String(data.get('brandId') ?? ''),
              status: String(data.get('status') ?? ''),
              stock: String(data.get('stock') ?? ''),
              onSale: data.get('onSale') === 'on',
              page: 1
            });
          }}
        >
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            بحث
            <Input name="q" defaultValue={filters.q} className="h-8 w-[14rem]" placeholder="اسم أو SKU" />
          </label>

          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            القسم
            <select name="categoryId" defaultValue={filters.categoryId} className="h-8 rounded-md border border-border bg-surface px-2 text-sm">
              <option value="">الكل</option>
              {flatten(categories).map((category) => (
                <option key={category.id} value={category.id}>
                  {category.label}
                </option>
              ))}
            </select>
          </label>

          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            البراند
            <select name="brandId" defaultValue={filters.brandId} className="h-8 rounded-md border border-border bg-surface px-2 text-sm">
              <option value="">الكل</option>
              {brands.map((brand) => (
                <option key={brand.id} value={brand.id}>
                  {brand.nameAr}
                </option>
              ))}
            </select>
          </label>

          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الحالة
            <select name="status" defaultValue={filters.status} className="h-8 rounded-md border border-border bg-surface px-2 text-sm">
              <option value="">الكل</option>
              <option value="published">منشور</option>
              <option value="draft">مسودة</option>
            </select>
          </label>

          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            المخزون
            <select name="stock" defaultValue={filters.stock} className="h-8 rounded-md border border-border bg-surface px-2 text-sm">
              <option value="">الكل</option>
              <option value="low">متوفر</option>
              <option value="out">نفد</option>
            </select>
          </label>

          <label className="flex items-center gap-2 pb-1 text-xs text-content-secondary">
            <input type="checkbox" name="onSale" defaultChecked={filters.onSale} />
            خصم فقط
          </label>

          <Button type="submit" size="sm" loading={pending}>
            تطبيق
          </Button>
        </form>
      </Card>

      {selected.length > 0 ? (
        <Card className="flex flex-wrap items-center gap-2 p-3">
          <span className="text-sm text-content-secondary">{selected.length} محدد</span>
          <Button size="sm" variant="secondary" onClick={() => runBulk('publish')} disabled={busy}>
            تفعيل
          </Button>
          <Button size="sm" variant="secondary" onClick={() => runBulk('unpublish')} disabled={busy}>
            إخفاء
          </Button>
          <Button size="sm" variant="danger" onClick={() => runBulk('delete')} disabled={busy}>
            حذف
          </Button>
          <span className="flex items-center gap-1">
            <Input
              dir="ltr"
              className="h-8 w-[5rem]"
              aria-label="نسبة تغيير السعر"
              value={percent}
              onChange={(event) => setPercent(event.target.value)}
            />
            <Button
              size="sm"
              variant="outline"
              disabled={busy}
              onClick={() => runBulk('price_percent', { pricePercent: Number(percent) })}
            >
              تغيير السعر بنسبة
            </Button>
          </span>
        </Card>
      ) : null}

      <DataTable
        caption="قائمة المنتجات"
        columns={columns}
        rows={products.items}
        getRowId={(product) => product.id}
        loading={pending}
        selectedIds={selected}
        onSelectionChange={setSelected}
        sortKey={sort.key}
        sortDirection={sort.direction}
        onSortChange={(key, direction) => navigate({ sort: SORT_FOR[`${key}:${direction}`] ?? 'newest', page: 1 })}
        pagination={{
          page: products.page,
          pageSize: products.pageSize,
          total: products.total,
          onPageChange: (page) => navigate({ page }),
          onPageSizeChange: (pageSize) => navigate({ pageSize, page: 1 })
        }}
        emptyTitle="لا توجد منتجات مطابقة"
        emptyDescription="جرّب تغيير الفلاتر أو أضف منتجًا جديدًا."
      />
    </div>
  );
}
