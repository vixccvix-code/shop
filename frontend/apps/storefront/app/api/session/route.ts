import { NextResponse } from 'next/server';
import { apiBaseUrl } from '@/lib/api-base-url';
import { SESSION_COOKIE } from '@/lib/account';

/**
 * T407: the customer's session. The access token stays in an httpOnly cookie, so no storefront component
 * ever holds it, and the account pages read it on the server.
 */
export async function POST(request: Request) {
  const body = (await request.json().catch(() => null)) as { mode?: string; name?: string; email?: string; password?: string } | null;

  if (!body?.email || !body.password) {
    return NextResponse.json({ code: 'auth.invalid' }, { status: 400 });
  }

  // One route for both: registering signs the customer in exactly as logging in does.
  const registering = body.mode === 'register';
  const upstream = await fetch(`${apiBaseUrl}/api/v1/auth/${registering ? 'register' : 'login'}`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify(registering ? { name: body.name ?? body.email, email: body.email, password: body.password } : { email: body.email, password: body.password }),
    cache: 'no-store'
  }).catch(() => null);

  if (!upstream?.ok) {
    return NextResponse.json({ code: upstream?.status === 403 ? 'auth.forbidden' : 'auth.invalid' }, { status: upstream?.status ?? 502 });
  }

  const payload = (await upstream.json()) as { accessToken: string };
  const response = NextResponse.json({ ok: true });

  response.cookies.set(SESSION_COOKIE, payload.accessToken, { httpOnly: true, sameSite: 'lax', path: '/', secure: false });

  return response;
}

export async function DELETE() {
  const response = NextResponse.json({ ok: true });
  response.cookies.delete(SESSION_COOKIE);

  return response;
}
