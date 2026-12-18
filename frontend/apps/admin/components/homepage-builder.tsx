'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input, Select } from '@shop/ui';

type Section = {
  id: string;
  section: {
    type: string;
    titleAr: string | null;
    titleEn: string | null;
    seeAllLink: string | null;
    config: string;
    sortOrder: number;
    isVisible: boolean;
    startsAt: string | null;
    endsAt: string | null;
  };
};

type BannerOption = { id: string; title: string; placement: string };
type CategoryOption = { id: string; name: string };
type BrandOption = { id: string; name: string };

const TYPES = [
  { value: 'hero_slider', label: 'سلايدر رئيسي' },
  { value: 'promo_banner_row', label: 'صف بانرين' },
  { value: 'product_carousel', label: 'شريط منتجات' },
  { value: 'category_strip', label: 'شريط أقسام' },
  { value: 'brand_strip', label: 'شريط براندات' },
  { value: 'campaign_banner', label: 'بانر حملة' },
  { value: 'html', label: 'HTML مخصص' }
];

const SOURCES = [
  { value: 'newest', label: 'الأحدث' },
  { value: 'best_selling', label: 'الأكثر مبيعًا' }
];

type Config = {
  bannerIds?: string[];
  categoryIds?: string[];
  brandIds?: string[];
  source?: string;
  tagCode?: string;
  limit?: number;
  autoplayMs?: number;
  html?: string;
};

function parseConfig(raw: string): Config {
  try {
    return JSON.parse(raw) as Config;
  } catch {
    return {};
  }
}

/**
 * T303: the homepage builder. Sections are dragged or arrowed into order, each type gets the settings 07
 * documents for it, and publishing drops the cache and tells the storefront to revalidate.
 */
export function HomepageBuilder({
  sections,
  banners,
  categories,
  brands
}: {
  sections: Section[];
  banners: BannerOption[];
  categories: CategoryOption[];
  brands: BrandOption[];
}) {
  const router = useRouter();
  const [order, setOrder] = useState(sections);
  const [dragId, setDragId] = useState<string | null>(null);
  const [editing, setEditing] = useState<Section | null>(null);
  const [type, setType] = useState('hero_slider');
  const [titleAr, setTitleAr] = useState('');
  const [seeAllLink, setSeeAllLink] = useState('');
  const [isVisible, setIsVisible] = useState(true);
  const [config, setConfig] = useState<Config>({});
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const openSection = (section: Section | null) => {
    setEditing(section);
    setType(section?.section.type ?? 'hero_slider');
    setTitleAr(section?.section.titleAr ?? '');
    setSeeAllLink(section?.section.seeAllLink ?? '');
    setIsVisible(section?.section.isVisible ?? true);
    setConfig(parseConfig(section?.section.config ?? '{}'));
    setError(null);
    setMessage(null);
  };

  const persistOrder = async (next: Section[]) => {
    setOrder(next);
    await fetch('/api/admin/home/sections/reorder', {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ ids: next.map((item) => item.id) })
    }).catch(() => null);
    router.refresh();
  };

  const move = (index: number, delta: number) => {
    const target = index + delta;

    if (target < 0 || target >= order.length) return;

    const item = order[index];

    if (!item) return;

    const next = [...order];
    next.splice(index, 1);
    next.splice(target, 0, item);
    void persistOrder(next);
  };

  const save = async () => {
    setBusy(true);
    setError(null);

    const payload = {
      type,
      titleAr,
      titleEn: null,
      seeAllLink: seeAllLink || null,
      config: JSON.stringify(config),
      sortOrder: editing?.section.sortOrder ?? order.length,
      isVisible,
      startsAt: editing?.section.startsAt ?? null,
      endsAt: editing?.section.endsAt ?? null
    };

    const response = await fetch(editing ? `/api/admin/home/sections/${editing.id}` : '/api/admin/home/sections', {
      method: editing ? 'PUT' : 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(payload)
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'section.save_failed');
      return;
    }

    setEditing(null);
    router.refresh();
  };

  const remove = async (id: string) => {
    await fetch(`/api/admin/home/sections/${id}`, { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  const publish = async () => {
    setBusy(true);
    const response = await fetch('/api/admin/home/publish', { method: 'POST' }).catch(() => null);
    setBusy(false);
    setMessage(response?.ok ? 'تم النشر. المتجر يتحدث خلال دقيقة.' : 'تعذر النشر.');
  };

  const toggleBanner = (id: string) => {
    const current = config.bannerIds ?? [];
    setConfig({ ...config, bannerIds: current.includes(id) ? current.filter((item) => item !== id) : [...current, id] });
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-xl font-semibold text-content-primary">الصفحة الرئيسية</h1>
        <div className="flex gap-2">
          <Button variant="secondary" onClick={() => openSection(null)}>إضافة سيكشن</Button>
          <Button loading={busy} onClick={publish}>نشر</Button>
        </div>
      </div>

      {message ? <p className="text-sm text-success-600">{message}</p> : null}

      <Card className="p-4">
        <CardTitle className="mb-2">ترتيب السيكشنز</CardTitle>
        <p className="mb-2 text-xs text-content-muted">اسحب السيكشن لأعلى أو لأسفل، أو استخدم الأسهم.</p>

        <ul className="flex flex-col gap-1">
          {order.length === 0 ? (
            <li className="rounded-md border border-border bg-page p-3 text-sm text-content-muted">لا توجد سيكشنز بعد.</li>
          ) : (
            order.map((section, index) => (
              <li
                key={section.id}
                draggable
                onDragStart={() => setDragId(section.id)}
                onDragOver={(event) => event.preventDefault()}
                onDrop={() => {
                  if (dragId && dragId !== section.id) {
                    const from = order.findIndex((item) => item.id === dragId);
                    const moved = order[from];

                    if (moved) {
                      const next = [...order];
                      next.splice(from, 1);
                      next.splice(index, 0, moved);
                      void persistOrder(next);
                    }
                  }
                  setDragId(null);
                }}
                className="flex items-center justify-between rounded-md border border-border bg-page px-2 py-1.5 text-sm"
              >
                <button type="button" onClick={() => openSection(section)} className="flex-1 text-right hover:text-brand-700">
                  {section.section.titleAr || TYPES.find((item) => item.value === section.section.type)?.label || section.section.type}
                  <span className="ms-2 text-xs text-content-muted">{section.section.type}</span>
                  {section.section.isVisible ? null : <span className="ms-2 text-xs text-content-muted">(مخفي)</span>}
                </button>
                <span className="flex items-center gap-1">
                  <button type="button" aria-label="أعلى" onClick={() => move(index, -1)} className="px-1 text-content-muted">↑</button>
                  <button type="button" aria-label="أسفل" onClick={() => move(index, 1)} className="px-1 text-content-muted">↓</button>
                  <Button size="sm" variant="ghost" onClick={() => remove(section.id)}>حذف</Button>
                </span>
              </li>
            ))
          )}
        </ul>
      </Card>

      {editing !== null || titleAr !== '' || message === null ? (
        <Card className="flex flex-col gap-3 p-4">
          <CardTitle>{editing ? 'تعديل سيكشن' : 'سيكشن جديد'}</CardTitle>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              النوع
              <Select value={type} onValueChange={setType} options={TYPES} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              العنوان
              <Input value={titleAr} onChange={(event) => setTitleAr(event.target.value)} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              رابط «مشاهدة الكل»
              <Input dir="ltr" value={seeAllLink} onChange={(event) => setSeeAllLink(event.target.value)} />
            </label>
            <label className="flex items-center gap-2 pt-5 text-xs text-content-secondary">
              <input type="checkbox" checked={isVisible} onChange={(event) => setIsVisible(event.target.checked)} />
              ظاهر في المتجر
            </label>
          </div>

          {/* The settings 07 documents per type. */}
          {type === 'hero_slider' || type === 'promo_banner_row' || type === 'campaign_banner' ? (
            <div>
              <p className="mb-1 text-xs text-content-secondary">البانرات في هذا السيكشن</p>
              <ul className="flex max-h-40 flex-col gap-1 overflow-y-auto rounded-md border border-border p-2">
                {banners.length === 0 ? (
                  <li className="text-xs text-content-muted">لا توجد بانرات. أضفها من شاشة البانرات أولًا.</li>
                ) : (
                  banners.map((banner) => (
                    <li key={banner.id}>
                      <label className="flex items-center gap-2 text-sm">
                        <input
                          type="checkbox"
                          checked={(config.bannerIds ?? []).includes(banner.id)}
                          onChange={() => toggleBanner(banner.id)}
                        />
                        {banner.title || 'بدون عنوان'}
                        <Badge variant="neutral">{banner.placement}</Badge>
                      </label>
                    </li>
                  ))
                )}
              </ul>
              {type === 'hero_slider' ? (
                <label className="mt-2 flex flex-col gap-1 text-xs text-content-secondary">
                  مدة العرض (مللي ثانية)
                  <Input
                    type="number"
                    value={config.autoplayMs ?? 5000}
                    onChange={(event) => setConfig({ ...config, autoplayMs: Number(event.target.value) })}
                  />
                </label>
              ) : null}
            </div>
          ) : null}

          {type === 'product_carousel' ? (
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                المصدر
                <Select value={config.source ?? 'newest'} onValueChange={(value) => setConfig({ ...config, source: value })} options={SOURCES} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                كود الوسم
                <Input dir="ltr" value={config.tagCode ?? ''} onChange={(event) => setConfig({ ...config, tagCode: event.target.value })} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                عدد المنتجات
                <Input type="number" value={config.limit ?? 12} onChange={(event) => setConfig({ ...config, limit: Number(event.target.value) })} />
              </label>
            </div>
          ) : null}

          {type === 'category_strip' ? (
            <div>
              <p className="mb-1 text-xs text-content-secondary">الأقسام</p>
              <div className="flex max-h-32 flex-wrap gap-2 overflow-y-auto rounded-md border border-border p-2">
                {categories.map((category) => (
                  <label key={category.id} className="flex items-center gap-1 text-xs">
                    <input
                      type="checkbox"
                      checked={(config.categoryIds ?? []).includes(category.id)}
                      onChange={() =>
                        setConfig({
                          ...config,
                          categoryIds: (config.categoryIds ?? []).includes(category.id)
                            ? (config.categoryIds ?? []).filter((id) => id !== category.id)
                            : [...(config.categoryIds ?? []), category.id]
                        })
                      }
                    />
                    {category.name}
                  </label>
                ))}
              </div>
            </div>
          ) : null}

          {type === 'brand_strip' ? (
            <div>
              <p className="mb-1 text-xs text-content-secondary">البراندات</p>
              <div className="flex max-h-32 flex-wrap gap-2 overflow-y-auto rounded-md border border-border p-2">
                {brands.map((brand) => (
                  <label key={brand.id} className="flex items-center gap-1 text-xs">
                    <input
                      type="checkbox"
                      checked={(config.brandIds ?? []).includes(brand.id)}
                      onChange={() =>
                        setConfig({
                          ...config,
                          brandIds: (config.brandIds ?? []).includes(brand.id)
                            ? (config.brandIds ?? []).filter((id) => id !== brand.id)
                            : [...(config.brandIds ?? []), brand.id]
                        })
                      }
                    />
                    {brand.name}
                  </label>
                ))}
              </div>
            </div>
          ) : null}

          {type === 'html' ? (
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              HTML
              <textarea
                dir="ltr"
                rows={5}
                value={config.html ?? ''}
                onChange={(event) => setConfig({ ...config, html: event.target.value })}
                className="w-full rounded-md border border-border bg-surface p-2 font-mono text-xs"
              />
            </label>
          ) : null}

          {error ? <p className="text-sm text-danger-600">{error}</p> : null}

          <div className="flex gap-2">
            <Button loading={busy} onClick={save}>حفظ</Button>
            <Button variant="ghost" onClick={() => setEditing(null)}>إلغاء</Button>
          </div>
        </Card>
      ) : null}
    </div>
  );
}
