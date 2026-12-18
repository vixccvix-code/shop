'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Badge, Button, Card, CardTitle, Input, formatDateTime } from '@shop/ui';

type User = { id: string; name: string; email: string; roleId: string; role: string; isActive: boolean; createdAt: string };
type Role = { id: string; name: string; permissions: string[] };

const labels: Record<string, string> = {
  'products.read': 'قراءة المنتجات',
  'products.write': 'تعديل المنتجات',
  'categories.write': 'تعديل الأقسام',
  'inventory.write': 'المخزون',
  'banners.write': 'البراندات',
  'homepage.write': 'الواجهة',
  'orders.read': 'قراءة الطلبات',
  'orders.manage': 'إدارة الطلبات',
  'settings.write': 'الإعدادات',
  'users.write': 'المستخدمون'
};

/** T505: the staff accounts, and the permission matrix that decides what a role can do. */
export function UsersScreen({ users, roles, permissions }: { users: User[]; roles: Role[]; permissions: string[] }) {
  const router = useRouter();
  const [draft, setDraft] = useState({ name: '', email: '', password: '', roleId: roles.find((role) => role.name === 'Staff')?.id ?? roles[0]?.id ?? '' });
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [matrix, setMatrix] = useState<Record<string, string[]>>(Object.fromEntries(roles.map((role) => [role.id, role.permissions])));
  const [savedRole, setSavedRole] = useState<string | null>(null);

  const create = async () => {
    setBusy(true);
    setError(null);

    const response = await fetch('/api/admin/users', {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(draft)
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      const problem = response ? await response.json().catch(() => null) : null;
      setError(problem?.code ?? 'user.create_failed');
      return;
    }

    setDraft({ ...draft, name: '', email: '', password: '' });
    router.refresh();
  };

  const toggle = (roleId: string, permission: string) =>
    setMatrix((current) => {
      const granted = current[roleId] ?? [];

      return {
        ...current,
        [roleId]: granted.includes(permission) ? granted.filter((entry) => entry !== permission) : [...granted, permission]
      };
    });

  const saveRole = async (roleId: string) => {
    const response = await fetch(`/api/admin/roles/${roleId}/permissions`, {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ permissions: matrix[roleId] ?? [] })
    }).catch(() => null);

    setSavedRole(response?.ok ? roleId : null);
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">المستخدمون والأدوار</h1>

      <Card className="p-0">
        <table className="w-full text-sm">
          <thead className="border-b border-border text-content-secondary">
            <tr>
              <th className="p-3 text-start">الاسم</th>
              <th className="p-3 text-start">البريد</th>
              <th className="p-3 text-start">الدور</th>
              <th className="p-3 text-start">أضيف في</th>
              <th className="p-3 text-start">الحالة</th>
            </tr>
          </thead>
          <tbody>
            {users.length === 0 ? (
              <tr><td colSpan={5} className="p-6 text-center text-content-muted">لا يوجد مستخدمون بعد.</td></tr>
            ) : (
              users.map((user) => (
                <tr key={user.id} className="border-b border-border last:border-0">
                  <td className="p-3">{user.name}</td>
                  <td className="p-3 text-content-secondary" dir="ltr">{user.email}</td>
                  <td className="p-3">{user.role}</td>
                  <td className="p-3 text-content-secondary" dir="ltr">{formatDateTime(user.createdAt)}</td>
                  <td className="p-3"><Badge variant={user.isActive ? 'success' : 'neutral'}>{user.isActive ? 'نشط' : 'موقوف'}</Badge></td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </Card>

      <Card className="flex flex-col gap-3 p-4">
        <CardTitle>مستخدم جديد</CardTitle>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الاسم
            <Input value={draft.name} onChange={(event) => setDraft({ ...draft, name: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            البريد
            <Input dir="ltr" value={draft.email} onChange={(event) => setDraft({ ...draft, email: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            كلمة المرور
            <Input dir="ltr" type="password" value={draft.password} onChange={(event) => setDraft({ ...draft, password: event.target.value })} />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            الدور
            <select
              value={draft.roleId}
              onChange={(event) => setDraft({ ...draft, roleId: event.target.value })}
              className="rounded-md border border-border px-3 py-2 text-sm"
            >
              {roles.filter((role) => role.name !== 'Customer').map((role) => (
                <option key={role.id} value={role.id}>{role.name}</option>
              ))}
            </select>
          </label>
        </div>
        {error ? <p className="text-sm text-danger-600">{error}</p> : null}
        <div><Button loading={busy} onClick={create}>إضافة</Button></div>
      </Card>

      <Card className="flex flex-col gap-3 p-4">
        <CardTitle>مصفوفة الصلاحيات</CardTitle>
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b border-border text-content-secondary">
              <tr>
                <th className="p-2 text-start">الصلاحية</th>
                {roles.filter((role) => role.name !== 'Customer').map((role) => (
                  <th key={role.id} className="p-2 text-center">{role.name}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {permissions.map((permission) => (
                <tr key={permission} className="border-b border-border last:border-0">
                  <td className="p-2">{labels[permission] ?? permission}</td>
                  {roles.filter((role) => role.name !== 'Customer').map((role) => (
                    <td key={role.id} className="p-2 text-center">
                      <input
                        type="checkbox"
                        checked={(matrix[role.id] ?? []).includes(permission)}
                        onChange={() => toggle(role.id, permission)}
                        aria-label={`${role.name} ${permission}`}
                      />
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <div className="flex gap-2">
          {roles.filter((role) => role.name !== 'Customer').map((role) => (
            <Button key={role.id} size="sm" variant="secondary" onClick={() => saveRole(role.id)}>
              {savedRole === role.id ? 'تم الحفظ' : `حفظ ${role.name}`}
            </Button>
          ))}
        </div>
      </Card>
    </div>
  );
}
