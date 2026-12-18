'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input } from '@shop/ui';

type Zone = { id: string; city: string; area: string | null; fee: number; etaTextAr: string | null; etaTextEn: string | null; isActive: boolean };

const empty = { city: '', area: '', fee: 0, etaTextAr: '', etaTextEn: '', isActive: true };

/** T402: shipping zones — a city, an optional area, a fee and a duration. Nothing else lives here. */
export function ShippingScreen({ zones }: { zones: Zone[] }) {
  const router = useRouter();
  const [form, setForm] = useState<typeof empty & { id?: string }>(empty);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const edit = (zone: Zone) =>
    setForm({ id: zone.id, city: zone.city, area: zone.area ?? '', fee: zone.fee, etaTextAr: zone.etaTextAr ?? '', etaTextEn: zone.etaTextEn ?? '', isActive: zone.isActive });

  const save = async () => {
    setBusy(true);
    setError(null);

    const response = await fetch(form.id ? `/api/admin/shipping-zones/${form.id}` : '/api/admin/shipping-zones', {
      method: form.id ? 'PUT' : 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({
        city: form.city,
        area: form.area || null,
        fee: Number(form.fee),
        etaTextAr: form.etaTextAr || null,
        etaTextEn: form.etaTextEn || null,
        isActive: form.isActive
      })
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      setError('zone.save_failed');
      return;
    }

    setForm(empty);
    router.refresh();
  };

  const remove = async (id: string) => {
    await fetch(`/api/admin/shipping-zones/${id}`, { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">مناطق الشحن</h1>

      <Card className="p-0">
        <table className="w-full text-sm">
          <thead className="border-b border-border text-content-secondary">
            <tr>
              <th className="p-3 text-start">المدينة</th>
              <th className="p-3 text-start">المنطقة</th>
              <th className="p-3 text-start">الرسوم</th>
              <th className="p-3 text-start">المدة</th>
              <th className="p-3 text-start">الحالة</th>
              <th className="p-3" />
            </tr>
          </thead>
          <tbody>
            {zones.length === 0 ? (
              <tr>
                <td colSpan={6} className="p-6 text-center text-content-muted">لا توجد مناطق بعد.</td>
              </tr>
            ) : (
              zones.map((zone) => (
                <tr key={zone.id} className="border-b border-border last:border-0">
                  <td className="p-3">{zone.city}</td>
                  <td className="p-3 text-content-secondary">{zone.area ?? '—'}</td>
                  <td className="p-3">{zone.fee}</td>
                  <td className="p-3 text-content-secondary">{zone.etaTextAr ?? '—'}</td>
                  <td className="p-3">
                    <Badge variant={zone.isActive ? 'success' : 'neutral'}>{zone.isActive ? 'مفعّلة' : 'موقوفة'}</Badge>
                  </td>
                  <td className="flex gap-2 p-3">
                    <Button size="sm" variant="secondary" onClick={() => edit(zone)}>تعديل</Button>
                    <Button size="sm" variant="ghost" onClick={() => remove(zone.id)}>حذف</Button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </Card>

      <Card className="flex flex-col gap-3 p-4">
        <CardTitle>{form.id ? 'تعديل منطقة' : 'منطقة جديدة'}</CardTitle>
        <p className="text-xs text-content-muted">
          الحد الأدنى للشحن المجاني ليس هنا: مكانه الوحيد في إعدادات المتجر، كما تنص BR-3.
        </p>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            المدينة
            <Input value={form.city} onChange={(event) => setForm({ ...form, city: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            المنطقة (اختياري)
            <Input value={form.area} onChange={(event) => setForm({ ...form, area: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الرسوم (ج.م)
            <Input type="number" value={form.fee} onChange={(event) => setForm({ ...form, fee: Number(event.target.value) })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            المدة
            <Input value={form.etaTextAr} onChange={(event) => setForm({ ...form, etaTextAr: event.target.value })} />
          </label>
          <label className="flex items-center gap-2 pt-5 text-xs text-content-secondary">
            <input type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} />
            مفعّلة
          </label>
        </div>

        {error ? <p className="text-sm text-danger-600">{error}</p> : null}

        <div className="flex gap-2">
          <Button loading={busy} onClick={save}>حفظ</Button>
          {form.id ? <Button variant="ghost" onClick={() => setForm(empty)}>إلغاء</Button> : null}
        </div>
      </Card>
    </div>
  );
}
