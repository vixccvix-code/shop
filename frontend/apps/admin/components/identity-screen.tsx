'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input } from '@shop/ui';

type Identity = {
  storeNameAr: string;
  storeNameEn: string | null;
  logoUrl: string | null;
  logoSquareUrl: string | null;
  faviconUrl: string | null;
  brandColor: string;
  brandScale: Record<string, string>;
  fontFamily: string;
  updatedAt: string;
};

type Rule = { id: string; description: string; foreground: string; background: string; required: number; actual: number; passed: boolean };
type Preview = { contrast: { pass: boolean; rules: Rule[]; suggestedBrandColor: string | null }; brandScale: Record<string, string> };

const FONTS = [
  { value: 'cairo', label: 'Cairo', className: 'font-cairo' },
  { value: 'ibm_plex_sans_arabic', label: 'IBM Plex Sans Arabic', className: 'font-ibm-plex-sans-arabic' },
  { value: 'tajawal', label: 'Tajawal', className: 'font-tajawal' }
];

/** 05 §4.9: the identity screen, with the contrast meter 11 §4.2 feeds. */
export function IdentityScreen({ identity, initialPreview }: { identity: Identity; initialPreview: Preview | null }) {
  const router = useRouter();
  const [storeNameAr, setStoreNameAr] = useState(identity.storeNameAr);
  const [storeNameEn, setStoreNameEn] = useState(identity.storeNameEn ?? '');
  const [brandColor, setBrandColor] = useState(identity.brandColor);
  const [fontFamily, setFontFamily] = useState(identity.fontFamily);
  const [logoUrl, setLogoUrl] = useState(identity.logoUrl);
  const [logoSquareUrl, setLogoSquareUrl] = useState(identity.logoSquareUrl);
  const [faviconUrl, setFaviconUrl] = useState(identity.faviconUrl);
  const [preview, setPreview] = useState<Preview | null>(initialPreview);
  const logoInput = useRef<HTMLInputElement>(null);
  const faviconInput = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const scale = preview?.brandScale ?? identity.brandScale;

  const runPreview = useCallback(async (color: string) => {
    const response = await fetch('/api/admin/settings/identity/preview', {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ brandColor: color, fontFamily })
    }).catch(() => null);

    if (response?.ok) {
      setPreview((await response.json()) as Preview);
    }
  }, [fontFamily]);

  useEffect(() => {
    if (/^#[0-9A-Fa-f]{6}$/.test(brandColor)) {
      void runPreview(brandColor);
    }
  }, [brandColor, runPreview]);

  const save = async () => {
    setBusy(true);
    setError(null);
    setMessage(null);

    const response = await fetch('/api/admin/settings/identity', {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ storeNameAr, storeNameEn, brandColor, fontFamily })
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'save.failed');
      return;
    }

    setMessage('تم الحفظ. المتجر يظهر بالهوية الجديدة خلال دقيقة.');
    router.refresh();
  };

  const upload = async (kind: 'logo' | 'favicon', file: File | undefined) => {
    if (!file) return;

    const form = new FormData();
    form.append('file', file);
    const response = await fetch(`/api/admin/settings/identity/${kind}`, { method: 'POST', body: form }).catch(() => null);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? `${kind}.failed`);
      return;
    }

    const body = (await response.json()) as { logoUrl: string; logoSquareUrl: string | null };

    if (kind === 'logo') {
      setLogoUrl(body.logoUrl);
      setLogoSquareUrl(body.logoSquareUrl);
    } else {
      setFaviconUrl(body.logoUrl);
    }

    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">الإعدادات ← الهوية</h1>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <div className="flex flex-col gap-4 lg:col-span-2">
          <Card className="p-4">
            <CardTitle className="mb-3">الاسم</CardTitle>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                الاسم (عربي)
                <Input value={storeNameAr} onChange={(event) => setStoreNameAr(event.target.value)} />
              </label>
              <label className="flex flex-col gap-1 text-xs text-content-secondary">
                الاسم (إنجليزي)
                <Input dir="ltr" value={storeNameEn} onChange={(event) => setStoreNameEn(event.target.value)} />
              </label>
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">اللوجو والفافيكون</CardTitle>
            <div className="flex flex-wrap items-center gap-2">
              {/* The native control never renders: it speaks English inside an Arabic screen. */}
              <input ref={logoInput} type="file" accept="image/*,.svg" className="hidden" onChange={(event) => upload('logo', event.target.files?.[0])} />
              <input ref={faviconInput} type="file" accept="image/*,.svg" className="hidden" onChange={(event) => upload('favicon', event.target.files?.[0])} />
              <Button size="sm" variant="secondary" onClick={() => logoInput.current?.click()}>
                اختر لوجو
              </Button>
              <Button size="sm" variant="secondary" onClick={() => faviconInput.current?.click()}>
                اختر فافيكون
              </Button>
            </div>

            <div className="mt-3 flex items-center gap-3">
              {logoUrl ? (
                <>
                  {/* Previews at the two sizes 05 §4.9 asks for, on a light and a dark surface. */}
                  <span className="flex h-10 w-20 items-center justify-center rounded-sm border border-border bg-white p-1">
                    {/* eslint-disable-next-line */}
                    <img src={logoUrl} alt="معاينة اللوجو" className="max-h-8 max-w-full object-contain" />
                  </span>
                  <span className="flex h-10 w-20 items-center justify-center rounded-sm bg-neutral-900 p-1">
                    {/* eslint-disable-next-line */}
                    <img src={logoUrl} alt="معاينة اللوجو على خلفية غامقة" className="max-h-8 max-w-full object-contain" />
                  </span>
                  {logoSquareUrl ? (
                    // eslint-disable-next-line
                    <img src={logoSquareUrl} alt="المربع المشتق" className="h-8 w-8 rounded-sm border border-border object-cover" />
                  ) : null}
                </>
              ) : (
                <p className="text-sm text-content-muted">بدون لوجو: يظهر اسم المتجر كنص.</p>
              )}
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">اللون الأساسي</CardTitle>
            <div className="flex flex-wrap items-center gap-3">
              <input
                type="color"
                aria-label="اللون الأساسي"
                value={brandColor}
                onChange={(event) => setBrandColor(event.target.value.toUpperCase())}
                className="h-10 w-16 rounded-md border border-border"
              />
              <Input dir="ltr" className="h-10 w-32" value={brandColor} onChange={(event) => setBrandColor(event.target.value.toUpperCase())} />
              {preview ? (
                <Badge variant={preview.contrast.pass ? 'success' : 'danger'}>
                  {preview.contrast.pass ? 'مطابق لـ WCAG AA' : 'غير مطابق'}
                </Badge>
              ) : null}
              {preview && !preview.contrast.pass && preview.contrast.suggestedBrandColor ? (
                <Button size="sm" variant="secondary" onClick={() => setBrandColor(preview.contrast.suggestedBrandColor!)}>
                  استخدم اللون المقترح {preview.contrast.suggestedBrandColor}
                </Button>
              ) : null}
            </div>

            <ul className="mt-4 flex flex-col gap-1 text-sm">
              {(preview?.contrast.rules ?? []).map((rule) => (
                <li key={rule.id} className="flex items-center justify-between gap-2 border-b border-border py-1 last:border-0">
                  <span className="text-content-secondary">
                    {rule.id} · {rule.description}
                  </span>
                  <span className={rule.passed ? 'text-success-600' : 'text-danger-600'} dir="ltr">
                    {rule.actual} / {rule.required} {rule.passed ? '✓' : '✕'}
                  </span>
                </li>
              ))}
            </ul>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-3">الخط</CardTitle>
            <div className="flex flex-col gap-2">
              {FONTS.map((font) => (
                <label key={font.value} className={`flex items-center gap-2 rounded-md border border-border p-2 ${font.className}`}>
                  <input type="radio" name="font" checked={fontFamily === font.value} onChange={() => setFontFamily(font.value)} />
                  <span className="text-base text-content-primary">{font.label}</span>
                  <span className="ms-auto text-sm text-content-secondary">متجر يبيع بالعربي</span>
                </label>
              ))}
            </div>
          </Card>
        </div>

        <div className="flex flex-col gap-4">
          <Card className="p-4">
            <CardTitle className="mb-3">معاينة حية</CardTitle>
            <div className="rounded-md border border-border p-3" style={{ ['--brand-600' as string]: scale['600'] }}>
              <div className="mb-2 flex items-center justify-between">
                <span className="text-sm font-semibold text-content-primary">{storeNameAr || 'اسم المتجر'}</span>
                {logoUrl ? (
                  // eslint-disable-next-line
                  <img src={logoUrl} alt="" className="h-6 object-contain" />
                ) : null}
              </div>
              <button type="button" className="rounded-md px-3 py-1.5 text-sm text-white" style={{ backgroundColor: scale['600'] }}>
                أضف للسلة
              </button>
              <p className="mt-2 text-sm" style={{ color: scale['600'] }}>
                رابط بلون البراند
              </p>
              <div className="mt-2 rounded-sm px-2 py-1 text-sm" style={{ backgroundColor: scale['50'], color: scale['700'] }}>
                عنصر نشط في القائمة
              </div>
            </div>
          </Card>

          <Card className="p-4">
            <CardTitle className="mb-2">آخر تحديث</CardTitle>
            <p className="text-sm text-content-secondary">{new Date(identity.updatedAt).toLocaleString('ar-EG')}</p>
            {faviconUrl ? <p className="mt-2 text-xs text-content-muted">الفافيكون مضبوط.</p> : null}
          </Card>

          <Button variant="primary" loading={busy} onClick={save} className="w-full">
            حفظ الهوية
          </Button>
          {message ? <p className="text-sm text-success-600">{message}</p> : null}
          {error ? <p className="text-sm text-danger-600">{error}</p> : null}
        </div>
      </div>
    </div>
  );
}
