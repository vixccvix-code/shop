import { NextResponse } from 'next/server';
import { SESSION_COOKIE } from '@/lib/session';
export async function GET(request: Request) {
  const token = new URL(request.url).searchParams.get('token') ?? '';
  const response = NextResponse.redirect(new URL('/products/56b6104c-5879-420b-a503-d414eab99e86', request.url));
  response.cookies.set(SESSION_COOKIE, token, { httpOnly: true, path: '/' });
  return response;
}
