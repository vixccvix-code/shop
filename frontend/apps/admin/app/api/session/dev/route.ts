import { NextResponse } from 'next/server';
import { SESSION_COOKIE } from '@/lib/session';
export async function GET(request: Request) {
  const token = new URL(request.url).searchParams.get('token') ?? '';
  const response = NextResponse.json({ ok: true });
  response.cookies.set(SESSION_COOKIE, token, { httpOnly: true, path: '/' });
  return response;
}
