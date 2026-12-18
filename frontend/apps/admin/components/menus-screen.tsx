'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button, Card, CardTitle, Input, Select } from '@shop/ui';

type MenuItem = {
  id: string | null;
  parentId: string | null;
  labelAr: string;
  labelEn: string | null;
  linkType: string;
  linkTarget: string | null;
  sortOrder: number;
  isActive: boolean;
};

const CODES = [
  { value: 'header', label: 'الهيدر' },
  { value: 'footer_1', label: 'الفوتر — العمود الأول' },
  { value: 'footer_2', label: 'الفوتر — العمود الثاني' }
];

const LINK_TYPES = ['url', 'category', 'product', 'brand', 'page', 'none'].map((value) => ({ value, label: value }));

/** T306: the header and footer menus, edited as a whole tree and saved in one PUT. */
export function MenusScreen({ menus }: { menus: Record<string, MenuItem[]> }) {
  const router = useRouter();
  const [code, setCode] = useState('header');
  const [items, setItems] = useState<MenuItem[]>(menus.header ?? []);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  const switchTo = (next: string) => {
    setCode(next);
    setItems(menus[next] ?? []);
    setMessage(null);
  };

  const add = () => {
    setItems([
      ...items,
      { id: null, parentId: null, labelAr: '', labelEn: null, linkType: 'url', linkTarget: '', sortOrder: items.length, isActive: true }
    ]);
  };

  const update = (index: number, changes: Partial<MenuItem>) => {
    setItems(items.map((item, position) => (position === index ? { ...item, ...changes } : item)));
  };

  const move = (index: number, delta: number) => {
    const target = index + delta;

    if (target < 0 || target >= items.length) return;

    const moved = items[index];

    if (!moved) return;

    const next = [...items];
    next.splice(index, 1);
    next.splice(target, 0, moved);
    setItems(next.map((entry, position) => ({ ...entry, sortOrder: position })));
  };

  const remove = (index: number) => {
    setItems(items.filter((_, position) => position !== index).map((entry, position) => ({ ...entry, sortOrder: position })));
  };

  const save = async () => {
    setBusy(true);
    setMessage(null);

    const response = await fetch(`/api/admin/menus/${code}`, {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({
        items: items.map((item, position) => ({
          id: item.id,
          parentId: item.parentId,
          labelAr: item.labelAr,
          labelEn: item.labelEn,
          linkType: item.linkType,
          linkTarget: item.linkTarget,
          sortOrder: position,
          isActive: item.isActive
        }))
      })
    }).catch(() => null);

    setBusy(false);
    setMessage(response?.ok ? 'تم الحفظ.' : 'تعذر الحفظ.');
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-xl font-semibold text-content-primary">القوائم</h1>
        <div className="flex items-center gap-2">
          <div className="w-[14rem]">
            <Select value={code} onValueChange={switchTo} options={CODES} />
          </div>
          <Button variant="secondary" onClick={add}>إضافة عنصر</Button>
          <Button loading={busy} onClick={save}>حفظ</Button>
        </div>
      </div>

      {message ? <p className="text-sm text-content-secondary">{message}</p> : null}

      <Card className="p-4">
        <CardTitle className="mb-2">عناصر القائمة</CardTitle>
        <p className="mb-3 text-xs text-content-muted">
          كل عنصر له عنوان ونوع رابط وهدفه. الترتيب بالأسهم، والحفظ يستبدل الشجرة كلها.
        </p>

        <ul className="flex flex-col gap-2">
          {items.length === 0 ? (
            <li className="rounded-md border border-border bg-page p-3 text-sm text-content-muted">لا توجد عناصر بعد.</li>
          ) : (
            items.map((item, index) => (
              <li key={`${item.id ?? 'new'}-${index}`} className="flex flex-wrap items-end gap-2 rounded-md border border-border bg-page p-2">
                <label className="flex flex-1 flex-col gap-1 text-xs text-content-secondary">
                  العنوان
                  <Input value={item.labelAr} onChange={(event) => update(index, { labelAr: event.target.value })} />
                </label>
                <label className="flex w-[9rem] flex-col gap-1 text-xs text-content-secondary">
                  نوع الرابط
                  <Select value={item.linkType} onValueChange={(value) => update(index, { linkType: value })} options={LINK_TYPES} />
                </label>
                <label className="flex flex-1 flex-col gap-1 text-xs text-content-secondary">
                  الهدف
                  <Input dir="ltr" value={item.linkTarget ?? ''} onChange={(event) => update(index, { linkTarget: event.target.value })} />
                </label>
                <label className="flex items-center gap-1 pb-2 text-xs text-content-secondary">
                  <input type="checkbox" checked={item.isActive} onChange={(event) => update(index, { isActive: event.target.checked })} />
                  مفعّل
                </label>
                <span className="flex items-center gap-1 pb-1">
                  <button type="button" aria-label="أعلى" onClick={() => move(index, -1)} className="px-1 text-content-muted">↑</button>
                  <button type="button" aria-label="أسفل" onClick={() => move(index, 1)} className="px-1 text-content-muted">↓</button>
                  <Button size="sm" variant="ghost" onClick={() => remove(index)}>حذف</Button>
                </span>
              </li>
            ))
          )}
        </ul>
      </Card>
    </div>
  );
}
