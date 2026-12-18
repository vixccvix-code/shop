import { NextResponse } from 'next/server';
import { cookies } from 'next/headers';
import { apiBaseUrl } from '@/lib/api-base-url';
import { SESSION_COOKIE } from '@/lib/account';

/**
 * T407: the browser's way to the account endpoints. The token stays in its httpOnly cookie; this handler
 * attaches it, so no client component holds a session.
 */
async function forward(request: Request, path: string[]) {
  const token = (await cookies()).get(SESSION_COOKIE)?.value;

  if (!token) {
    return NextResponse.json({ code: 'auth.unauthorized' }, { status: 401 });
  }

  const url = new URL(request.url);
  const target = `${apiBaseUrl}/api/v1/me/${path.join('/')}${url.search}`;
  const body = request.method === 'GET' || request.method === 'DELETE' ? undefined : await request.text();

  const upstream = await fetch(target, {
    method: request.method,
    headers: { authorization: `Bearer ${token}`, 'content-type': 'application/json' },
    body: body && body.length > 0 ? body : undefined,
    cache: 'no-store'
  }).catch(() => null);

  if (!upstream) {
    return NextResponse.json({ code: 'api.unreachable' }, { status: 502 });
  }

  const payload = await upstream.text();

  return new NextResponse(upstream.status === 204 ? null : payload, {
    status: upstream.status,
    headers: { 'content-type': upstream.headers.get('content-type') ?? 'application/json' }
  });
}

export async function GET(request: Request, { params }: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await params).path);
}

export async function POST(request: Request, { params }: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await params).path);
}

export async function PUT(request: Request, { params }: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await params).path);
}

export async function DELETE(request: Request, { params }: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await params).path);
}
