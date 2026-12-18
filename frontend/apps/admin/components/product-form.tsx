'use client';

import { useEffect, useMemo, useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input, Switch, formatMoney } from '@shop/ui';
import type { BrandRow, CategoryNode } from '@/lib/api';

export type SpecificationRow = { labelAr: string; valueAr: string; labelEn: string; valueEn: string };

export type ProductFormValues = {
  sku: string;
  barcode: string;
  nameAr: string;
  nameEn: string;
  slug: string;
  brandId: string;
  shortDescAr: string;
  descriptionAr: string;
  price: string;
  discountType: '' | 'percent' | 'fixed';
  discountValue: string;
  discountStartsAt: string;
  discountEndsAt: string;
  stockQty: string;
  lowStockThreshold: string;
  status: 'draft' | 'published';
  categoryIds: string[];
  primaryCategoryId: string;
  tagIds: string[];
  seoTitle: string;
  seoDescription: string;
  specifications: SpecificationRow[];
};

export type ProductImageRow = { id: string; url: string; thumbUrl: string | null; isMain: boolean; sortOrder: number };

export const emptyValues: ProductFormValues = {
  sku: '',
  barcode: '',
  nameAr: '',
  nameEn: '',
  slug: '',
  brandId: '',
  shortDescAr: '',
  descriptionAr: '',
  price: '0',
  discountType: '',
  discountValue: '',
  discountStartsAt: '',
  discountEndsAt: '',
  stockQty: '0',
  lowStockThreshold: '5',
  status: 'draft',
  categoryIds: [],
  primaryCategoryId: '',
  tagIds: [],
  seoTitle: '',
  seoDescription: '',
  specifications: []
};

const flatten = (nodes: CategoryNode[], depth = 0): { id: string; label: string; depth: number }[] =>
  nodes.flatMap((node) => [
    { id: node.id, label: node.nameAr, depth },
    ...flatten(node.children, depth + 1)
  ]);

const toIso = (value: string) => (value ? new Date(value).toISOString() : null);

export function ProductForm({
  mode,
  productId,
  initial,
  images,
  categories,
  brands,
  tags
}: {
  mode: 'create' | 'edit';
  productId?: string;
  initial: ProductFormValues;
  images: ProductImageRow[];
  categories: CategoryNode[];
  brands: BrandRow[];
  tags: { id: string; nameAr: string }[];
}) {
  const router = useRouter();
  const [values, setValues] = useState<ProductFormValues>(initial);
  const [dirty, setDirty] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);

  const set = <K extends keyof ProductFormValues>(key: K, value: ProductFormValues[K]) => {
    setValues((current) => ({ ...current, [key]: value }));
    setDirty(true);
  };

  useEffect(() => {
    if (!dirty) return;

    const warn = (event: BeforeUnloadEvent) => {
      event.preventDefault();
      event.returnValue = '';
    };

    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [dirty]);

  const salePrice = useMemo(() => {
    const price = Number(values.price) || 0;
    const value = Number(values.discountValue) || 0;

    if (!values.discountType || value <= 0) return price;

    const amount = values.discountType === 'percent' ? (price * value) / 100 : value;

    return Math.max(0, Math.round((price - amount) * 100) / 100);
  }, [values.price, values.discountType, values.discountValue]);

  const payload = () => ({
    sku: values.sku,
    barcode: values.barcode || null,
    nameAr: values.nameAr,
    nameEn: values.nameEn || null,
    slug: values.slug,
    brandId: values.brandId || null,
    shortDescAr: values.shortDescAr || null,
    shortDescEn: null,
    descriptionAr: values.descriptionAr || null,
    descriptionEn: null,
    specifications: values.specifications.filter((row) => row.labelAr && row.valueAr),
    price: Number(values.price) || 0,
    discount:
      values.discountType && Number(values.discountValue) > 0
        ? {
            type: values.discountType,
            value: Number(values.discountValue),
            startsAt: toIso(values.discountStartsAt),
            endsAt: toIso(values.discountEndsAt)
          }
        : null,
    stockQty: Number(values.stockQty) || 0,
    lowStockThreshold: Number(values.lowStockThreshold) || 0,
    status: values.status,
    categoryIds: values.categoryIds,
    primaryCategoryId: values.primaryCategoryId || null,
    tagIds: values.tagIds,
    seoTitle: values.seoTitle || null,
    seoDescription: values.seoDescription || null
  });

  const save = async (publish: boolean) => {
    setBusy(true);
    setError(null);

    const body = { ...payload(), status: publish ? 'published' : values.status };
    const response = await fetch(mode === 'create' ? '/api/admin/products' : `/api/admin/products/${productId}`, {
      method: mode === 'create' ? 'POST' : 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(body)
    }).catch(() => null);

    if (!response || (!response.ok && response.status !== 201 && response.status !== 204)) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'save.failed');
      setBusy(false);
      return;
    }

    setDirty(false);
    setBusy(false);
    router.push('/products');
    router.refresh();
  };

  const upload = async (files: FileList | null) => {
    if (!files || files.length === 0 || !productId) return;

    setUploading(true);

    for (const file of Array.from(files)) {
      const form = new FormData();
      form.append('file', file);
      await fetch(`/api/admin/products/${productId}/images`, { method: 'POST', body: form }).catch(() => null);
    }

    setUploading(false);
    router.refresh();
  };

  const categoryOptions = flatten(categories);
  const inputClass = 'h-9';

  return (
    <div className="flex flex-col gap-4 pb-24">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-xl font-semibold text-content-primary">
          {mode === 'create' ? 'إضافة منتج' : 'تعديل منتج'}
        </h1>
        {error ? <Badge variant="danger">{error}</Badge> : null}
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <div className="flex flex-col gap-4 lg:col-span-2">
          <Card className="p-4">
            <CardTitle className="mb-3">المعلومات الأساسية</CardTitle>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                الاسم (عربي)
                <Input className={inputClass} value={values.nameAr} onChange={(event) => set('nameAr', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                الاسم (إنجليزي)
                <Input dir="ltr" className={inputClass} value={values.nameEn} onChange={(event) => set('nameEn', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                البراند
                <select
                  className="h-9 rounded-md border border-border bg-surface px-2 text-sm"
                  value={values.brandId}
                  onChange={(event) => set('brandId', event.target.value)}
                >
                  <option value="">بدون</option>
                  {brands.map((brand) => (
                    <option key={brand.id} value={brand.id}>
                      {brand.nameAr}
                    </option>
                  ))}
                </select>
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                وصف مختصر
                <Input className={inputClass} value={values.shortDescAr} onChange={(event) => set('shortDescAr', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary sm:col-span-2">
                الوصف
                <textarea
                  className="min-h-[8rem] rounded-md border border-border bg-surface p-2 text-sm"
                  value={values.descriptionAr}
                  onChange={(event) => set('descriptionAr', event.target.value)}
                />
              </label>
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">التسعير</CardTitle>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                السعر
                <Input dir="ltr" inputMode="decimal" className={inputClass} value={values.price} onChange={(event) => set('price', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                نوع الخصم
                <select
                  className="h-9 rounded-md border border-border bg-surface px-2 text-sm"
                  value={values.discountType}
                  onChange={(event) => set('discountType', event.target.value as ProductFormValues['discountType'])}
                >
                  <option value="">بدون خصم</option>
                  <option value="percent">نسبة %</option>
                  <option value="fixed">مبلغ ثابت</option>
                </select>
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                قيمة الخصم
                <Input
                  dir="ltr"
                  inputMode="decimal"
                  className={inputClass}
                  value={values.discountValue}
                  onChange={(event) => set('discountValue', event.target.value)}
                  disabled={!values.discountType}
                />
              </label>
              <div className="flex flex-col gap-1 text-xs text-content-secondary">
                سعر البيع بعد الخصم
                <span className="flex h-9 items-center gap-2 text-sm font-medium text-content-primary">
                  {formatMoney(salePrice)}
                  {salePrice < Number(values.price) ? (
                    <Badge variant="danger">
                      <span dir="ltr">-{Math.round(((Number(values.price) - salePrice) / (Number(values.price) || 1)) * 100)}%</span>
                    </Badge>
                  ) : null}
                </span>
              </div>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                بداية الخصم
                <Input type="datetime-local" dir="ltr" className={inputClass} value={values.discountStartsAt} onChange={(event) => set('discountStartsAt', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                نهاية الخصم
                <Input type="datetime-local" dir="ltr" className={inputClass} value={values.discountEndsAt} onChange={(event) => set('discountEndsAt', event.target.value)} />
              </label>
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">المخزون</CardTitle>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                SKU
                <Input dir="ltr" className={inputClass} value={values.sku} onChange={(event) => set('sku', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                Barcode
                <Input dir="ltr" className={inputClass} value={values.barcode} onChange={(event) => set('barcode', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                الكمية
                <Input dir="ltr" inputMode="numeric" className={inputClass} value={values.stockQty} onChange={(event) => set('stockQty', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                حد التنبيه
                <Input dir="ltr" inputMode="numeric" className={inputClass} value={values.lowStockThreshold} onChange={(event) => set('lowStockThreshold', event.target.value)} />
              </label>
            </div>
          </Card>

          <Card className="p-4">
            <div className="mb-3 flex items-center justify-between">
              <CardTitle>المواصفات</CardTitle>
              <Button
                size="sm"
                variant="secondary"
                onClick={() => set('specifications', [...values.specifications, { labelAr: '', valueAr: '', labelEn: '', valueEn: '' }])}
              >
                + إضافة صف
              </Button>
            </div>

            {values.specifications.length === 0 ? (
              <p className="text-sm text-content-muted">لا مواصفات بعد.</p>
            ) : (
              <div className="flex flex-col gap-2">
                {values.specifications.map((row, index) => (
                  <div key={index} className="flex items-center gap-2">
                    <Input
                      className="h-9"
                      placeholder="الخاصية (الخامة)"
                      value={row.labelAr}
                      onChange={(event) => {
                        const next = [...values.specifications];
                        next[index] = { ...row, labelAr: event.target.value };
                        set('specifications', next);
                      }}
                    />
                    <Input
                      className="h-9"
                      placeholder="القيمة (قطن)"
                      value={row.valueAr}
                      onChange={(event) => {
                        const next = [...values.specifications];
                        next[index] = { ...row, valueAr: event.target.value };
                        set('specifications', next);
                      }}
                    />
                    <Button
                      size="sm"
                      variant="ghost"
                      aria-label="أعلى"
                      disabled={index === 0}
                      onClick={() => {
                        const next = [...values.specifications];
                        [next[index - 1], next[index]] = [next[index]!, next[index - 1]!];
                        set('specifications', next);
                      }}
                    >
                      ↑
                    </Button>
                    <Button
                      size="sm"
                      variant="ghost"
                      aria-label="أسفل"
                      disabled={index === values.specifications.length - 1}
                      onClick={() => {
                        const next = [...values.specifications];
                        [next[index + 1], next[index]] = [next[index]!, next[index + 1]!];
                        set('specifications', next);
                      }}
                    >
                      ↓
                    </Button>
                    <Button
                      size="sm"
                      variant="ghost"
                      aria-label="حذف الصف"
                      onClick={() => set('specifications', values.specifications.filter((_, position) => position !== index))}
                    >
                      ✕
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">SEO</CardTitle>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                الرابط (slug)
                <Input dir="ltr" className={inputClass} value={values.slug} onChange={(event) => set('slug', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                عنوان الصفحة
                <Input className={inputClass} value={values.seoTitle} onChange={(event) => set('seoTitle', event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary sm:col-span-2">
                وصف الصفحة
                <Input className={inputClass} value={values.seoDescription} onChange={(event) => set('seoDescription', event.target.value)} />
              </label>
            </div>
          </Card>
        </div>

        <div className="flex flex-col gap-4">
          <Card className="p-4">
            <CardTitle className="mb-3">الحالة</CardTitle>
            <Switch
              label={values.status === 'published' ? 'منشور' : 'مسودة'}
              checked={values.status === 'published'}
              onCheckedChange={(checked) => set('status', checked ? 'published' : 'draft')}
            />
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">الأقسام</CardTitle>
            <div className="flex max-h-64 flex-col gap-1 overflow-y-auto">
              {categoryOptions.map((category) => (
                <label key={category.id} className="flex items-center gap-2 text-sm" style={{ paddingInlineStart: `${category.depth * 12}px` }}>
                  <input
                    type="checkbox"
                    checked={values.categoryIds.includes(category.id)}
                    onChange={(event) =>
                      set(
                        'categoryIds',
                        event.target.checked
                          ? [...values.categoryIds, category.id]
                          : values.categoryIds.filter((id) => id !== category.id)
                      )
                    }
                  />
                  {category.label}
                </label>
              ))}
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">الوسوم</CardTitle>
            <div className="flex flex-wrap gap-2">
              {tags.length === 0 ? <p className="text-sm text-content-muted">لا وسوم بعد.</p> : null}
              {tags.map((tag) => (
                <label key={tag.id} className="flex items-center gap-1 text-sm">
                  <input
                    type="checkbox"
                    checked={values.tagIds.includes(tag.id)}
                    onChange={(event) =>
                      set('tagIds', event.target.checked ? [...values.tagIds, tag.id] : values.tagIds.filter((id) => id !== tag.id))
                    }
                  />
                  {tag.nameAr}
                </label>
              ))}
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">الصور</CardTitle>
            {mode === 'create' ? (
              <p className="text-sm text-content-muted">احفظ المنتج أولاً ثم ارفع صوره.</p>
            ) : (
              <>
                <input
                  type="file"
                  accept="image/*"
                  multiple
                  disabled={uploading}
                  onChange={(event) => upload(event.target.files)}
                  className="mb-2 block w-full text-sm"
                />
                {uploading ? <p className="text-sm text-content-muted">جارٍ الرفع…</p> : null}
                <div className="grid grid-cols-3 gap-2">
                  {images.map((image) => (
                    <img
                      key={image.id}
                      src={image.thumbUrl ?? image.url}
                      alt=""
                      className="h-16 w-full rounded-sm border border-border object-cover"
                    />
                  ))}
                </div>
              </>
            )}
          </Card>
        </div>
      </div>

      <div className="fixed inset-x-0 bottom-0 z-sticky border-t border-border bg-surface p-3">
        <div className="mx-auto flex max-w-6xl items-center justify-end gap-2">
          <Button variant="ghost" onClick={() => router.push('/products')} disabled={busy}>
            إلغاء
          </Button>
          <Button variant="secondary" loading={busy} onClick={() => save(false)}>
            حفظ
          </Button>
          <Button variant="primary" loading={busy} onClick={() => save(true)}>
            حفظ ونشر
          </Button>
        </div>
      </div>
    </div>
  );
}
