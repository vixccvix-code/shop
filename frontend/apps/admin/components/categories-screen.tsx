'use client';

import { useMemo, useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button, Card, CardTitle, Input, Switch } from '@shop/ui';
import type { CategoryNode } from '@/lib/api';

type Draft = {
  id: string | null;
  parentId: string;
  nameAr: string;
  nameEn: string;
  slug: string;
  imageUrl: string;
  icon: string;
  showInMenu: boolean;
  isActive: boolean;
  seoTitle: string;
  seoDescription: string;
};

const emptyDraft: Draft = {
  id: null,
  parentId: '',
  nameAr: '',
  nameEn: '',
  slug: '',
  imageUrl: '',
  icon: '',
  showInMenu: true,
  isActive: true,
  seoTitle: '',
  seoDescription: ''
};

const toDraft = (node: CategoryNode): Draft => ({
  id: node.id,
  parentId: node.parentId ?? '',
  nameAr: node.nameAr,
  nameEn: node.nameEn ?? '',
  slug: node.slug,
  imageUrl: node.imageUrl ?? '',
  icon: node.icon ?? '',
  showInMenu: node.showInMenu,
  isActive: node.isActive,
  seoTitle: '',
  seoDescription: ''
});

const flatten = (nodes: CategoryNode[], depth = 0): { node: CategoryNode; depth: number }[] =>
  nodes.flatMap((node) => [{ node, depth }, ...flatten(node.children, depth + 1)]);

/**
 * 05 §4.3: the tree on the right with drag, the edit form on the left.
 *
 * Drag semantics, stated because the spec says "drag" without defining it: dropping a node onto
 * another makes it that node's child, and the two arrows beside each row move it among its siblings.
 * That covers both operations the tree needs (reparent and reorder) without inventing a drop-zone
 * geometry the spec does not describe.
 */
export function CategoriesScreen({ tree }: { tree: CategoryNode[] }) {
  const router = useRouter();
  const [draft, setDraft] = useState<Draft>(emptyDraft);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [dragId, setDragId] = useState<string | null>(null);

  const rows = useMemo(() => flatten(tree), [tree]);

  const call = async (path: string, init: RequestInit) => {
    setBusy(true);
    setError(null);
    const response = await fetch(path, {
      ...init,
      headers: { 'content-type': 'application/json', ...(init.headers ?? {}) }
    }).catch(() => null);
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
      parentId: draft.parentId || null,
      nameAr: draft.nameAr,
      nameEn: draft.nameEn || null,
      slug: draft.slug,
      imageUrl: draft.imageUrl || null,
      icon: draft.icon || null,
      showInMenu: draft.showInMenu,
      isActive: draft.isActive,
      seoTitle: draft.seoTitle || null,
      seoDescription: draft.seoDescription || null
    });

    const ok = draft.id
      ? await call(`/api/admin/categories/${draft.id}`, { method: 'PUT', body })
      : await call('/api/admin/categories', { method: 'POST', body });

    if (ok) setDraft(emptyDraft);
  };

  const remove = async () => {
    if (!draft.id) return;

    const ok = await call(`/api/admin/categories/${draft.id}`, { method: 'DELETE' });

    if (ok) setDraft(emptyDraft);
  };

  const reparent = async (childId: string, parentId: string | null) => {
    await call('/api/admin/categories/reorder', {
      method: 'PUT',
      body: JSON.stringify({ positions: [{ id: childId, parentId, sortOrder: 0 }] })
    });
  };

  const moveSibling = async (node: CategoryNode, direction: -1 | 1) => {
    const siblings = node.parentId
      ? (rows.find((row) => row.node.id === node.parentId)?.node.children ?? [])
      : tree;
    const index = siblings.findIndex((sibling) => sibling.id === node.id);
    const target = index + direction;

    if (target < 0 || target >= siblings.length) return;

    const reordered = [...siblings];
    [reordered[index], reordered[target]] = [reordered[target]!, reordered[index]!];

    await call('/api/admin/categories/reorder', {
      method: 'PUT',
      body: JSON.stringify({
        positions: reordered.map((sibling, position) => ({
          id: sibling.id,
          parentId: sibling.parentId,
          sortOrder: position
        }))
      })
    });
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">الأقسام</h1>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
        <Card className="p-4">
          <CardTitle className="mb-3">الشجرة</CardTitle>
          <p className="mb-2 text-xs text-content-muted">اسحب قسمًا وأفلته على قسم آخر لتصبح قسمًا فرعيًا، أو استخدم الأسهم للترتيب بين الأشقاء.</p>

          <ul className="flex flex-col gap-1">
            {rows.map(({ node, depth }) => (
              <li
                key={node.id}
                draggable
                onDragStart={() => setDragId(node.id)}
                onDragOver={(event) => event.preventDefault()}
                onDrop={(event) => {
                  event.preventDefault();
                  if (dragId && dragId !== node.id) {
                    void reparent(dragId, node.id);
                  }
                  setDragId(null);
                }}
                style={{ paddingInlineStart: `${depth * 16}px` }}
                className="flex items-center justify-between rounded-md border border-border bg-page px-2 py-1 text-sm"
              >
                <button type="button" onClick={() => setDraft(toDraft(node))} className="flex-1 text-right hover:text-brand-700">
                  {node.nameAr}
                  {node.isActive ? null : <span className="ms-2 text-xs text-content-muted">(غير مفعّل)</span>}
                </button>
                <span className="flex items-center gap-1">
                  <button type="button" onClick={() => moveSibling(node, -1)} aria-label="أعلى" className="text-content-muted">
                    ↑
                  </button>
                  <button type="button" onClick={() => moveSibling(node, 1)} aria-label="أسفل" className="text-content-muted">
                    ↓
                  </button>
                </span>
              </li>
            ))}
          </ul>

          {rows.length === 0 ? <p className="text-sm text-content-muted">لا أقسام بعد.</p> : null}
        </Card>
        <Card className="p-4">
          <div className="mb-3 flex items-center justify-between">
            <CardTitle>{draft.id ? 'تعديل قسم' : 'قسم جديد'}</CardTitle>
            {draft.id ? (
              <Button size="sm" variant="ghost" onClick={() => setDraft(emptyDraft)}>
                قسم جديد
              </Button>
            ) : null}
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              الاسم (عربي)
              <Input value={draft.nameAr} onChange={(event) => setDraft({ ...draft, nameAr: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              الاسم (إنجليزي)
              <Input dir="ltr" value={draft.nameEn} onChange={(event) => setDraft({ ...draft, nameEn: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              الرابط (slug)
              <Input dir="ltr" value={draft.slug} onChange={(event) => setDraft({ ...draft, slug: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              القسم الأب
              <select
                className="h-10 rounded-md border border-border bg-surface px-2 text-sm"
                value={draft.parentId}
                onChange={(event) => setDraft({ ...draft, parentId: event.target.value })}
              >
                <option value="">بدون (قسم رئيسي)</option>
                {rows
                  .filter((row) => row.node.id !== draft.id)
                  .map((row) => (
                    <option key={row.node.id} value={row.node.id}>
                      {'— '.repeat(row.depth)}
                      {row.node.nameAr}
                    </option>
                  ))}
              </select>
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              الأيقونة
              <Input dir="ltr" value={draft.icon} onChange={(event) => setDraft({ ...draft, icon: event.target.value })} />
            </label>
            <label className="flex flex-col gap-1 text-xs text-content-secondary">
              رابط الصورة
              <Input dir="ltr" value={draft.imageUrl} onChange={(event) => setDraft({ ...draft, imageUrl: event.target.value })} />
            </label>
          </div>

          <div className="mt-3 flex flex-wrap items-center gap-4">
            <Switch label="إظهار في القائمة" checked={draft.showInMenu} onCheckedChange={(checked) => setDraft({ ...draft, showInMenu: checked })} />
            <Switch label="مفعّل" checked={draft.isActive} onCheckedChange={(checked) => setDraft({ ...draft, isActive: checked })} />
          </div>

          {error ? <p className="mt-3 text-sm text-danger-600">{error}</p> : null}

          <div className="mt-4 flex items-center gap-2">
            <Button variant="primary" loading={busy} onClick={save} disabled={!draft.nameAr || !draft.slug}>
              حفظ
            </Button>
            {draft.id ? (
              <Button variant="danger" loading={busy} onClick={remove}>
                حذف
              </Button>
            ) : null}
          </div>
        </Card>

      </div>
    </div>
  );
}
