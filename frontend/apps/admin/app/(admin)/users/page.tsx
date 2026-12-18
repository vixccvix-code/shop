import { Card } from '@shop/ui';
import { UsersScreen } from '@/components/users-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type User = { id: string; name: string; email: string; roleId: string; role: string; isActive: boolean; createdAt: string };
type Role = { id: string; name: string; permissions: string[] };

/** T505: the users screen and the permission matrix. */
export default async function UsersPage() {
  const [users, roles, permissions] = await Promise.all([
    apiFetch<User[]>('/api/v1/admin/users'),
    apiFetch<Role[]>('/api/v1/admin/roles'),
    apiFetch<string[]>('/api/v1/admin/permissions')
  ]);

  if (users === null || roles === null || permissions === null) {
    return <Card className="p-6">تعذر تحميل المستخدمين.</Card>;
  }

  return <UsersScreen users={users} roles={roles} permissions={permissions} />;
}
