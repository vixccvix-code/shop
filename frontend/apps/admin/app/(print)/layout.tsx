import { cookies } from 'next/headers';
import { redirect } from 'next/navigation';
import { SESSION_COOKIE } from '@/lib/session';

/**
 * T406's print route lives outside the admin shell on purpose: a printed order goes to a courier, and the
 * sidebar, the nav and the search box have no business on that page. It still needs a session — the order
 * detail it prints is not public.
 */
export default async function PrintLayout({ children }: { children: React.ReactNode }) {
  const token = (await cookies()).get(SESSION_COOKIE)?.value;

  if (!token) {
    redirect('/login');
  }

  return <div className="bg-white text-black">{children}</div>;
}
