'use client';

import { useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input, Select } from '@shop/ui';

type BannerInput = {
  titleAr: string;
  titleEn: string;
  subtitleAr: string;
  subtitleEn: string;
  buttonTextAr: string;
  buttonTextEn: string;
  imageDesktopUrl: string;
  imageMobileUrl: string;
  bgToken: string;
  badgeTextAr: string;
  badgeTextEn: string;
  badgeToken: string;
  placement: string;
  linkType: string;
  linkTarget: string;
  sortOrder: number;
  startsAt: string | null;
  endsAt: string | null;
  isActive: boolean;
};

type BannerView = { id: string; banner: BannerInput };

const PLACEMENTS = [
  { value: 'hero', label: 'هيرو (سلايدر)' },
  { value: 'promo_row', label: 'صف بانرين' },
  { value: 'campaign', label: 'بانر حملة' }
];

const TOKENS = [
  'brand_soft',
  'accent_soft',
  'success_soft',
  'warning_soft',
  'danger_soft',
  'neutral_soft',
  'gradient_warm',
  'gradient_cool'
].map((value) => ({ value, label: value }));

const LINK_TYPES = ['none', 'product', 'category', 'brand', 'page', 'url'].map((value) => ({ value, label: value }));

const emptyBanner: BannerInput = {
  titleAr: '',
  titleEn: '',
  subtitleAr: '',
  subtitleEn: '',
  buttonTextAr: 'تسوق الآن',
  buttonTextEn: '',
  imageDesktopUrl: '',
  imageMobileUrl: '',
  bgToken: 'gradient_cool',
  badgeTextAr: '',
  badgeTextEn: '',
  badgeToken: 'danger_soft',
  placement: 'hero',
  linkType: 'url',
  linkTarget: '',
  sortOrder: 0,
  startsAt: null,
  endsAt: null,
  isActive: true
};

/** T302: the banners screen — upload with both ratios, badge, link, scheduling and the two-size preview. */
export function BannersScreen({ banners }: { banners: BannerView[] }) {
  const router = useRouter();
  const [editing, setEditing] = useState<BannerView | null>(null);
  const [form, setForm] = useState<BannerInput>(emptyBanner);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const desktopInput = useRef<HTMLInputElement>(null);
  const mobileInput = useRef<HTMLInputElement>(null);

  const open = (banner: BannerView | null) => {
    setEditing(banner);
    setForm(banner ? { ...banner.banner } : emptyBanner);
    setError(null);
  };

  const upload = async (kind: 'desktop' | 'mobile', file: File | undefined) => {
    if (!file) return;

    const body = new FormData();
    body.append(kind, file);
    const response = await fetch('/api/admin/banners/upload', { method: 'POST', body }).catch(() => null);

    if (!response?.ok) {
      setError('banner.image_invalid');
      return;
    }

    const result = (await response.json()) as { imageDesktopUrl: string; imageMobileUrl: string | null };

    setForm((current) => ({
      ...current,
      imageDesktopUrl: result.imageDesktopUrl ?? current.imageDesktopUrl,
      imageMobileUrl: result.imageMobileUrl ?? current.imageMobileUrl
    }));
  };

  const save = async () => {
    setBusy(true);
    setError(null);

    const payload = {
      ...form,
      startsAt: form.startsAt ? new Date(form.startsAt).toISOString() : null,
      endsAt: form.endsAt ? new Date(form.endsAt).toISOString() : null
    };

    const response = await fetch(editing ? `/api/admin/banners/${editing.id}` : '/api/admin/banners', {
      method: editing ? 'PUT' : 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(payload)
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'banner.save_failed');
      return;
    }

    setEditing(null);
    router.refresh();
  };

  const remove = async (id: string) => {
    await fetch(`/api/admin/banners/${id}`, { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-semibold text-content-primary">البانرات</h1>
        <Button onClick={() => open(null)}>إضافة بانر</Button>
      </div>

      <Card className="p-0">
        <table className="w-full text-sm">
          <thead className="border-b border-border text-content-secondary">
            <tr>
              <th className="p-3 text-start">العنوان</th>
              <th className="p-3 text-start">الموضع</th>
              <th className="p-3 text-start">الحالة</th>
              <th className="p-3 text-start">الترتيب</th>
              <th className="p-3" />
            </tr>
          </thead>
          <tbody>
            {banners.length === 0 ? (
              <tr>
                <td colSpan={5} className="p-6 text-center text-content-muted">لا توجد بانرات بعد.</td>
              </tr>
            ) : (
              banners.map((banner) => (
                <tr key={banner.id} className="border-b border-border last:border-0">
                  <td className="p-3">{banner.banner.titleAr || 'بدون عنوان'}</td>
                  <td className="p-3 text-content-secondary">{banner.banner.placement}</td>
                  <td className="p-3">
                    <Badge variant={banner.banner.isActive ? 'success' : 'neutral'}>
                      {banner.banner.isActive ? 'مفعّل' : 'موقوف'}
                    </Badge>
                  </td>
                  <td className="p-3 text-content-secondary">{banner.banner.sortOrder}</td>
                  <td className="flex gap-2 p-3">
                    <Button size="sm" variant="secondary" onClick={() => open(banner)}>تعديل</Button>
                    <Button size="sm" variant="ghost" onClick={() => remove(banner.id)}>حذف</Button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </Card>

      {editing !== null || form !== emptyBanner ? (
        <Card className="flex flex-col gap-3 p-4">
          <CardTitle>{editing ? 'تعديل بانر' : 'بانر جديد'}</CardTitle>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              العنوان (عربي)
              <Input value={form.titleAr} onChange={(event) => setForm({ ...form, titleAr: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              العنوان الفرعي (عربي)
              <Input value={form.subtitleAr} onChange={(event) => setForm({ ...form, subtitleAr: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              نص الزر
              <Input value={form.buttonTextAr} onChange={(event) => setForm({ ...form, buttonTextAr: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              نص الشارة
              <Input value={form.badgeTextAr} onChange={(event) => setForm({ ...form, badgeTextAr: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              الموضع
              <Select value={form.placement} onValueChange={(value) => setForm({ ...form, placement: value })} options={PLACEMENTS} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              لون الخلفية (توكن)
              <Select value={form.bgToken} onValueChange={(value) => setForm({ ...form, bgToken: value })} options={TOKENS} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              لون الشارة (توكن)
              <Select value={form.badgeToken} onValueChange={(value) => setForm({ ...form, badgeToken: value })} options={TOKENS} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              الترتيب
              <Input type="number" value={form.sortOrder} onChange={(event) => setForm({ ...form, sortOrder: Number(event.target.value) })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              نوع الرابط
              <Select value={form.linkType} onValueChange={(value) => setForm({ ...form, linkType: value })} options={LINK_TYPES} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              هدف الرابط
              <Input dir="ltr" value={form.linkTarget} onChange={(event) => setForm({ ...form, linkTarget: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              يبدأ في
              <Input
                type="datetime-local"
                value={form.startsAt ? form.startsAt.slice(0, 16) : ''}
                onChange={(event) => setForm({ ...form, startsAt: event.target.value ? new Date(event.target.value).toISOString() : null })}
              />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              ينتهي في
              <Input
                type="datetime-local"
                value={form.endsAt ? form.endsAt.slice(0, 16) : ''}
                onChange={(event) => setForm({ ...form, endsAt: event.target.value ? new Date(event.target.value).toISOString() : null })}
              />
            </label>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <input ref={desktopInput} type="file" accept="image/*" className="hidden" onChange={(event) => upload('desktop', event.target.files?.[0])} />
            <input ref={mobileInput} type="file" accept="image/*" className="hidden" onChange={(event) => upload('mobile', event.target.files?.[0])} />
            <Button size="sm" variant="secondary" onClick={() => desktopInput.current?.click()}>صورة الديسكتوب (3:1)</Button>
            <Button size="sm" variant="secondary" onClick={() => mobileInput.current?.click()}>صورة الموبايل</Button>
            <label className="flex items-center gap-2 text-xs text-content-secondary">
              <input type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} />
              مفعّل
            </label>
          </div>

          {/* The two previews 05 §4.8 asks for: the desktop ratio and the mobile one. */}
          <div className="flex flex-wrap items-start gap-3">
            <div className="w-full max-w-md">
              <p className="mb-1 text-xs text-content-secondary">معاينة الديسكتوب 3:1</p>
              <div className="flex aspect-[3/1] items-center justify-center overflow-hidden rounded-md border border-border bg-page">
                {form.imageDesktopUrl ? (
                  // eslint-disable-next-line
                  <img src={form.imageDesktopUrl} alt="" className="h-full w-full object-cover" />
                ) : (
                  <span className="text-xs text-content-muted">بدون صورة</span>
                )}
              </div>
            </div>
            <div className="w-[8rem]">
              <p className="mb-1 text-xs text-content-secondary">معاينة الموبايل</p>
              <div className="flex aspect-[4/5] items-center justify-center overflow-hidden rounded-md border border-border bg-page">
                {form.imageMobileUrl ? (
                  // eslint-disable-next-line
                  <img src={form.imageMobileUrl} alt="" className="h-full w-full object-cover" />
                ) : (
                  <span className="text-xs text-content-muted">—</span>
                )}
              </div>
            </div>
          </div>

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
