import { NextResponse, type NextRequest } from 'next/server';
import { SESSION_COOKIE } from '@/lib/session';

/**
 * T010: every admin route needs a session. When the access cookie expires the request lands on
 * /login; the refresh cookie is exchanged there by the session route.
 */
export function middleware(request: NextRequest) {
  const { pathname } = request.nextUrl;
  const hasSession = request.cookies.has(SESSION_COOKIE);

  if (pathname === '/login') {
    return hasSession ? NextResponse.redirect(new URL('/', request.url)) : NextResponse.next();
  }

  if (!hasSession) {
    const login = new URL('/login', request.url);
    return NextResponse.redirect(login);
  }

  return NextResponse.next();
}

export const config = {
  // fonts and the theme stylesheet are public assets: they must load before a session exists.
  matcher: ['/((?!api/session|api/admin|fonts|_next/static|_next/image|favicon.ico).*)']
};
