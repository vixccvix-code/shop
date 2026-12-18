import { NextResponse } from 'next/server';
import { cookies } from 'next/headers';
import { apiBaseUrl } from '@/lib/api-base-url';
import { SESSION_COOKIE } from '@/lib/session';

/**
 * The browser's only way to the API. The access token stays in its httpOnly cookie: this handler
 * attaches it and forwards the call, so no admin screen has to hold a token in JavaScript.
 */
async function forward(request: Request, path: string[]) {
  const token = (await cookies()).get(SESSION_COOKIE)?.value;

  if (!token) {
    return NextResponse.json({ code: 'auth.unauthorized' }, { status: 401 });
  }

  const url = new URL(request.url);
  // Everything under this proxy is an admin route (BR-5 keeps them under /api/v1/admin).
  const target = `${apiBaseUrl}/api/v1/admin/${path.join('/')}${url.search}`;

  const body = request.method === 'GET' || request.method === 'DELETE' ? undefined : await request.arrayBuffer();
  const contentType = request.headers.get('content-type') ?? 'application/json';

  const upstream = await fetch(target, {
    method: request.method,
    headers: { authorization: `Bearer ${token}`, 'content-type': contentType },
    body: body && body.byteLength > 0 ? body : undefined,
    cache: 'no-store'
  }).catch(() => null);

  if (!upstream) {
    return NextResponse.json({ code: 'api.unreachable' }, { status: 502 });
  }

  const payload = await upstream.text();

  // 204 and friends must not carry a body, and Response throws if they do.
  const noContent = upstream.status === 204 || upstream.status === 205 || upstream.status === 304;

  return new NextResponse(noContent ? null : payload, {
    status: upstream.status,
    headers: { 'content-type': upstream.headers.get('content-type') ?? 'application/json' }
  });
}

export async function GET(request: Request, context: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await context.params).path);
}

export async function POST(request: Request, context: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await context.params).path);
}

export async function PUT(request: Request, context: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await context.params).path);
}

export async function PATCH(request: Request, context: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await context.params).path);
}

export async function DELETE(request: Request, context: { params: Promise<{ path: string[] }> }) {
  return forward(request, (await context.params).path);
}
