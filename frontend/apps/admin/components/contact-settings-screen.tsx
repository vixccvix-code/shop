'use client';

import { useState } from 'react';
import { Button, Card, CardTitle, Input } from '@shop/ui';

type Contact = { phone: string | null; whatsApp: string | null; email: string | null; address: string | null; workingHours: string | null };

/** T504: the contact block the storefront footer shows. */
export function ContactSettingsScreen({ contact }: { contact: Contact }) {
  const [form, setForm] = useState<Contact>(contact);
  const [saved, setSaved] = useState(false);
  const [busy, setBusy] = useState(false);

  const save = async () => {
    setBusy(true);
    setSaved(false);

    const response = await fetch('/api/admin/settings/contact', {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(form)
    }).catch(() => null);

    setBusy(false);
    setSaved(Boolean(response?.ok));
  };

  const field = (key: keyof Contact, label: string, dir?: 'ltr') => (
    <label className="flex flex-col gap-1 text-xs text-content-secondary">
      {label}
      <Input dir={dir} value={form[key] ?? ''} onChange={(event) => setForm({ ...form, [key]: event.target.value })} />
    </label>
  );

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">بيانات التواصل</h1>

      <Card className="flex flex-col gap-3 p-4">
        <CardTitle>ما يظهر في تذييل المتجر</CardTitle>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          {field('phone', 'الهاتف', 'ltr')}
          {field('whatsApp', 'واتساب', 'ltr')}
          {field('email', 'البريد الإلكتروني', 'ltr')}
          {field('workingHours', 'مواعيد العمل')}
          <div className="sm:col-span-2">{field('address', 'العنوان')}</div>
        </div>

        <div className="flex items-center gap-3">
          <Button loading={busy} onClick={save}>حفظ</Button>
          {saved ? <span className="text-sm text-success-700">تم الحفظ.</span> : null}
        </div>

        <p className="text-xs text-content-muted">العملة ثابتة على الجنيه المصري في الكود، ومكتوبة على كل طلب، فمش إعداد هنا.</p>
      </Card>
    </div>
  );
}
