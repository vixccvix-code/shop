'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input, formatDateTime } from '@shop/ui';

type Page = { id: string; slug: string; titleAr: string; titleEn: string | null; contentAr: string | null; contentEn: string | null; isPublished: boolean; updatedAt: string };

const empty = { slug: '', titleAr: '', titleEn: '', contentAr: '', contentEn: '', isPublished: true };

/** T504: the static pages — about, shipping, returns, faq, privacy, terms. */
export function PagesScreen({ pages }: { pages: Page[] }) {
  const router = useRouter();
  const [form, setForm] = useState<typeof empty & { editing?: string }>(empty);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const save = async () => {
    setBusy(true);
    setError(null);

    const response = await fetch(form.editing ? `/api/admin/pages/${form.editing}` : '/api/admin/pages', {
      method: form.editing ? 'PUT' : 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({
        slug: form.slug,
        titleAr: form.titleAr,
        titleEn: form.titleEn || null,
        contentAr: form.contentAr || null,
        contentEn: form.contentEn || null,
        isPublished: form.isPublished
      })
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'page.save_failed');
      return;
    }

    setForm(empty);
    router.refresh();
  };

  const remove = async (slug: string) => {
    await fetch(`/api/admin/pages/${slug}`, { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">الصفحات الثابتة</h1>

      <Card className="p-0">
        <table className="w-full text-sm">
          <thead className="border-b border-border text-content-secondary">
            <tr>
              <th className="p-3 text-start">العنوان</th>
              <th className="p-3 text-start">الرابط</th>
              <th className="p-3 text-start">آخر تعديل</th>
              <th className="p-3 text-start">الحالة</th>
              <th className="p-3" />
            </tr>
          </thead>
          <tbody>
            {pages.length === 0 ? (
              <tr><td colSpan={5} className="p-6 text-center text-content-muted">لا توجد صفحات بعد.</td></tr>
            ) : (
              pages.map((page) => (
                <tr key={page.id} className="border-b border-border last:border-0">
                  <td className="p-3">{page.titleAr}</td>
                  <td className="p-3 font-mono text-xs text-content-muted" dir="ltr">/{page.slug}</td>
                  <td className="p-3 text-content-secondary" dir="ltr">{formatDateTime(page.updatedAt)}</td>
                  <td className="p-3"><Badge variant={page.isPublished ? 'success' : 'neutral'}>{page.isPublished ? 'منشورة' : 'مسودة'}</Badge></td>
                  <td className="flex gap-2 p-3">
                    <Button size="sm" variant="secondary" onClick={() => setForm({ editing: page.slug, slug: page.slug, titleAr: page.titleAr, titleEn: page.titleEn ?? '', contentAr: page.contentAr ?? '', contentEn: page.contentEn ?? '', isPublished: page.isPublished })}>تعديل</Button>
                    <Button size="sm" variant="ghost" onClick={() => remove(page.slug)}>حذف</Button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </Card>

      <Card className="flex flex-col gap-3 p-4">
        <CardTitle>{form.editing ? 'تعديل صفحة' : 'صفحة جديدة'}</CardTitle>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الرابط (بالإنجليزي)
            <Input dir="ltr" value={form.slug} disabled={Boolean(form.editing)} onChange={(event) => setForm({ ...form, slug: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            العنوان
            <Input value={form.titleAr} onChange={(event) => setForm({ ...form, titleAr: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary sm:col-span-2">
            المحتوى
            <textarea
              value={form.contentAr}
              onChange={(event) => setForm({ ...form, contentAr: event.target.value })}
              rows={5}
              className="rounded-md border border-border px-3 py-2 text-sm"
            />
          </label>
          <label className="flex items-center gap-2 text-xs text-content-secondary">
            <input type="checkbox" checked={form.isPublished} onChange={(event) => setForm({ ...form, isPublished: event.target.checked })} />
            منشورة
          </label>
        </div>

        {error ? <p className="text-sm text-danger-600">{error}</p> : null}

        <div className="flex gap-2">
          <Button loading={busy} onClick={save}>حفظ</Button>
          {form.editing ? <Button variant="ghost" onClick={() => setForm(empty)}>إلغاء</Button> : null}
        </div>
      </Card>
    </div>
  );
}
