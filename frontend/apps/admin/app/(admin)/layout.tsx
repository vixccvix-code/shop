import { cookies } from 'next/headers';
import { AdminShell } from '@/components/admin-shell';
import { SESSION_COOKIE } from '@/lib/session';

/** The shell wraps every authenticated screen; the login route stays outside this group. */
export default async function AdminLayout({ children }: { children: React.ReactNode }) {
  const cookieStore = await cookies();
  const token = cookieStore.get(SESSION_COOKIE)?.value;

  // The access token is a JWT; the email claim is enough to show who is signed in without a call.
  let email = '';

  if (token) {
    try {
      const payload = JSON.parse(Buffer.from(token.split('.')[1] ?? '', 'base64url').toString('utf8')) as { email?: string };
      email = payload.email ?? '';
    } catch {
      email = '';
    }
  }

  return <AdminShell userEmail={email}>{children}</AdminShell>;
}
