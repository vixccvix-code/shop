'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input, Select } from '@shop/ui';

type Coupon = {
  id: string;
  code: string;
  type: string;
  value: number;
  minSubtotal: number | null;
  maxDiscount: number | null;
  maxUses: number | null;
  usedCount: number;
  startsAt: string | null;
  endsAt: string | null;
  isActive: boolean;
};

const TYPES = [
  { value: 'percent', label: 'نسبة %' },
  { value: 'fixed', label: 'مبلغ ثابت' }
];

const empty = { code: '', type: 'percent', value: 10, minSubtotal: '', maxDiscount: '', maxUses: '', startsAt: '', endsAt: '', isActive: true };

/** T403: coupons — the code, its discount, and the limits that decide whether it can be used. */
export function CouponsScreen({ coupons }: { coupons: Coupon[] }) {
  const router = useRouter();
  const [form, setForm] = useState<typeof empty & { id?: string }>(empty);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const edit = (coupon: Coupon) =>
    setForm({
      id: coupon.id,
      code: coupon.code,
      type: coupon.type,
      value: coupon.value,
      minSubtotal: coupon.minSubtotal?.toString() ?? '',
      maxDiscount: coupon.maxDiscount?.toString() ?? '',
      maxUses: coupon.maxUses?.toString() ?? '',
      startsAt: coupon.startsAt ? coupon.startsAt.slice(0, 16) : '',
      endsAt: coupon.endsAt ? coupon.endsAt.slice(0, 16) : '',
      isActive: coupon.isActive
    });

  const save = async () => {
    setBusy(true);
    setError(null);

    const number = (value: string) => (value.trim() === '' ? null : Number(value));

    const response = await fetch(form.id ? `/api/admin/coupons/${form.id}` : '/api/admin/coupons', {
      method: form.id ? 'PUT' : 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({
        code: form.code,
        type: form.type,
        value: Number(form.value),
        minSubtotal: number(form.minSubtotal),
        maxDiscount: number(form.maxDiscount),
        maxUses: number(form.maxUses),
        startsAt: form.startsAt ? new Date(form.startsAt).toISOString() : null,
        endsAt: form.endsAt ? new Date(form.endsAt).toISOString() : null,
        isActive: form.isActive
      })
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'coupon.save_failed');
      return;
    }

    setForm(empty);
    router.refresh();
  };

  const remove = async (id: string) => {
    await fetch(`/api/admin/coupons/${id}`, { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">الكوبونات</h1>

      <Card className="p-0">
        <table className="w-full text-sm">
          <thead className="border-b border-border text-content-secondary">
            <tr>
              <th className="p-3 text-start">الكود</th>
              <th className="p-3 text-start">الخصم</th>
              <th className="p-3 text-start">الحد الأدنى</th>
              <th className="p-3 text-start">أقصى خصم</th>
              <th className="p-3 text-start">الاستخدام</th>
              <th className="p-3 text-start">الحالة</th>
              <th className="p-3" />
            </tr>
          </thead>
          <tbody>
            {coupons.length === 0 ? (
              <tr>
                <td colSpan={7} className="p-6 text-center text-content-muted">لا توجد كوبونات بعد.</td>
              </tr>
            ) : (
              coupons.map((coupon) => (
                <tr key={coupon.id} className="border-b border-border last:border-0">
                  <td className="p-3 font-mono text-xs" dir="ltr">{coupon.code}</td>
                  <td className="p-3">{coupon.type === 'percent' ? `${coupon.value}%` : `${coupon.value} ج.م.`}</td>
                  <td className="p-3 text-content-secondary">{coupon.minSubtotal ?? '—'}</td>
                  <td className="p-3 text-content-secondary">{coupon.maxDiscount ?? '—'}</td>
                  <td className="p-3 text-content-secondary">{coupon.usedCount}{coupon.maxUses ? ` / ${coupon.maxUses}` : ''}</td>
                  <td className="p-3">
                    <Badge variant={coupon.isActive ? 'success' : 'neutral'}>{coupon.isActive ? 'مفعّل' : 'موقوف'}</Badge>
                  </td>
                  <td className="flex gap-2 p-3">
                    <Button size="sm" variant="secondary" onClick={() => edit(coupon)}>تعديل</Button>
                    <Button size="sm" variant="ghost" onClick={() => remove(coupon.id)}>حذف</Button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </Card>

      <Card className="flex flex-col gap-3 p-4">
        <CardTitle>{form.id ? 'تعديل كوبون' : 'كوبون جديد'}</CardTitle>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الكود
            <Input dir="ltr" value={form.code} onChange={(event) => setForm({ ...form, code: event.target.value.toUpperCase() })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            النوع
            <Select value={form.type} onValueChange={(value) => setForm({ ...form, type: value })} options={TYPES} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            القيمة
            <Input type="number" value={form.value} onChange={(event) => setForm({ ...form, value: Number(event.target.value) })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الحد الأدنى للسلة
            <Input value={form.minSubtotal} onChange={(event) => setForm({ ...form, minSubtotal: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            أقصى خصم
            <Input value={form.maxDiscount} onChange={(event) => setForm({ ...form, maxDiscount: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            أقصى عدد استخدام
            <Input value={form.maxUses} onChange={(event) => setForm({ ...form, maxUses: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            يبدأ في
            <Input type="datetime-local" value={form.startsAt} onChange={(event) => setForm({ ...form, startsAt: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            ينتهي في
            <Input type="datetime-local" value={form.endsAt} onChange={(event) => setForm({ ...form, endsAt: event.target.value })} />
          </label>
          <label className="flex items-center gap-2 pt-5 text-xs text-content-secondary">
            <input type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} />
            مفعّل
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
