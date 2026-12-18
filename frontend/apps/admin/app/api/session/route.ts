import { NextResponse } from 'next/server';
import type { components } from '@shop/api-client/schema';
import { apiBaseUrl } from '@/lib/api-base-url';
import { ADMIN_ROLES, REFRESH_COOKIE, SESSION_COOKIE } from '@/lib/session';

type LoginRequest = components['schemas']['LoginRequest'];

/**
 * The API answers /auth/login with this shape, but it does not yet declare a response type in its
 * OpenAPI document, so the generated schema cannot supply it. This is a stopgap; the moment the
 * controller declares its response, delete this type and read it from @shop/api-client/schema.
 */
type LoginBody = {
  accessToken: string;
  accessTokenExpiresAt: string;
  user: { id: string; email: string; roles: string[]; permissions: string[] };
};

const isAdmin = (roles: readonly string[]) => roles.some((role) => ADMIN_ROLES.includes(role as never));

const refreshFromUpstream = (setCookie: string | null): string | null => {
  if (!setCookie) return null;
  const match = /(?:^|,\s*)shop_refresh=([^;]+)/.exec(setCookie);
  return match?.[1] ?? null;
};

const cookieOptions = (maxAge: number) => ({
  httpOnly: true,
  sameSite: 'lax' as const,
  secure: process.env.NODE_ENV === 'production',
  path: '/',
  maxAge
});

/**
 * T010: the browser never sees a token. This handler calls the API's login, keeps the access token
 * and the API's refresh token in httpOnly cookies on the admin origin, and rejects non-admin accounts.
 */
export async function POST(request: Request) {
  const body = (await request.json().catch(() => null)) as LoginRequest | null;

  if (!body?.email || !body.password) {
    return NextResponse.json({ code: 'auth.invalid_credentials' }, { status: 400 });
  }

  const upstream = await fetch(`${apiBaseUrl}/api/v1/auth/login`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ email: body.email, password: body.password }),
    cache: 'no-store'
  });

  if (!upstream.ok) {
    const problem = (await upstream.json().catch(() => null)) as { code?: string } | null;
    return NextResponse.json(
      { code: problem?.code ?? 'auth.invalid_credentials' },
      { status: upstream.status }
    );
  }

  const session = (await upstream.json()) as LoginBody;

  if (!isAdmin(session.user.roles)) {
    // 06: the admin app is for store staff only; a customer account is authenticated but forbidden here.
    return NextResponse.json({ code: 'auth.not_admin' }, { status: 403 });
  }

  const refresh = refreshFromUpstream(upstream.headers.get('set-cookie'));
  const accessMaxAge = Math.max(
    60,
    Math.floor((new Date(session.accessTokenExpiresAt).getTime() - Date.now()) / 1000)
  );

  const response = NextResponse.json({
    ok: true,
    user: { email: session.user.email, roles: session.user.roles }
  });

  response.cookies.set(SESSION_COOKIE, session.accessToken, cookieOptions(accessMaxAge));
  if (refresh) {
    response.cookies.set(REFRESH_COOKIE, refresh, cookieOptions(60 * 60 * 24 * 7));
  }

  return response;
}

/** Ends the session at the API as well, so the refresh token is revoked rather than orphaned. */
export async function DELETE(request: Request) {
  const refresh = request.headers.get('cookie')?.match(new RegExp(`${REFRESH_COOKIE}=([^;]+)`))?.[1];

  if (refresh) {
    await fetch(`${apiBaseUrl}/api/v1/auth/logout`, {
      method: 'POST',
      headers: { cookie: `shop_refresh=${refresh}` },
      cache: 'no-store'
    }).catch(() => undefined);
  }

  const response = NextResponse.json({ ok: true });
  response.cookies.delete(SESSION_COOKIE);
  response.cookies.delete(REFRESH_COOKIE);
  return response;
}
