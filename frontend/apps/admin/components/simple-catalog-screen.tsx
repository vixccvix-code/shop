'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button, Card, CardTitle, Input, Switch } from '@shop/ui';

type Field = { key: string; label: string; ltr?: boolean };

export type CatalogRow = { id: string; [key: string]: string | boolean | null };

/**
 * The brands and tags screens are the same shape: a list, an editor with two or three fields, and a
 * delete. One component for both rather than two copies that drift.
 */
export function SimpleCatalogScreen({
  title,
  endpoint,
  fields,
  rows,
  hasActive = false
}: {
  title: string;
  endpoint: string;
  fields: Field[];
  rows: CatalogRow[];
  hasActive?: boolean;
}) {
  const router = useRouter();
  const [draft, setDraft] = useState<Record<string, string>>({});
  const [active, setActive] = useState(true);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const call = async (path: string, init: RequestInit) => {
    setBusy(true);
    setError(null);
    const response = await fetch(path, { ...init, headers: { 'content-type': 'application/json' } }).catch(() => null);
    setBusy(false);

    if (!response || (!response.ok && response.status !== 201)) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'save.failed');
      return false;
    }

    router.refresh();
    return true;
  };

  const save = async () => {
    const body = JSON.stringify({
      ...Object.fromEntries(fields.map((field) => [field.key, draft[field.key] ?? ''])),
      ...(hasActive ? { isActive: active } : {})
    });

    const ok = editingId
      ? await call(`${endpoint}/${editingId}`, { method: 'PUT', body })
      : await call(endpoint, { method: 'POST', body });

    if (ok) {
      setDraft({});
      setEditingId(null);
    }
  };

  const remove = async (id: string) => {
    await call(`${endpoint}/${id}`, { method: 'DELETE' });
  };

  const startEdit = (row: CatalogRow) => {
    setEditingId(row.id);
    setDraft(Object.fromEntries(fields.map((field) => [field.key, String(row[field.key] ?? '')])));
    setActive(row.isActive !== false);
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">{title}</h1>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
        <Card className="p-4">
          <CardTitle className="mb-3">{editingId ? 'تعديل' : 'إضافة'}</CardTitle>

          <div className="flex flex-col gap-3">
            {fields.map((field) => (
              <label key={field.key} className="flex flex-col gap-1 text-xs text-content-secondary">
                {field.label}
                <Input
                  dir={field.ltr ? 'ltr' : undefined}
                  value={draft[field.key] ?? ''}
                  onChange={(event) => setDraft({ ...draft, [field.key]: event.target.value })}
                />
              </label>
            ))}

            {hasActive ? <Switch label="مفعّل" checked={active} onCheckedChange={setActive} /> : null}
          </div>

          {error ? <p className="mt-3 text-sm text-danger-600">{error}</p> : null}

          <div className="mt-4 flex items-center gap-2">
            <Button variant="primary" loading={busy} onClick={save}>
              حفظ
            </Button>
            {editingId ? (
              <Button variant="ghost" onClick={() => { setEditingId(null); setDraft({}); }}>
                إلغاء
              </Button>
            ) : null}
          </div>
        </Card>

        <Card className="p-4">
          <CardTitle className="mb-3">القائمة</CardTitle>

          {rows.length === 0 ? (
            <p className="text-sm text-content-muted">لا عناصر بعد.</p>
          ) : (
            <table className="w-full text-right text-sm">
              <thead>
                <tr className="border-b border-border text-content-secondary">
                  {fields.map((field) => (
                    <th key={field.key} className="py-2 font-medium">
                      {field.label}
                    </th>
                  ))}
                  <th className="py-2" />
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.id} className="border-b border-border last:border-0">
                    {fields.map((field) => (
                      <td key={field.key} className="py-2 text-content-primary" dir={field.ltr ? 'ltr' : undefined}>
                        {String(row[field.key] ?? '')}
                      </td>
                    ))}
                    <td className="py-2">
                      <span className="flex items-center justify-end gap-2">
                        <Button size="sm" variant="ghost" onClick={() => startEdit(row)}>
                          تعديل
                        </Button>
                        <Button size="sm" variant="ghost" onClick={() => remove(row.id)}>
                          حذف
                        </Button>
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Card>
      </div>
    </div>
  );
}
