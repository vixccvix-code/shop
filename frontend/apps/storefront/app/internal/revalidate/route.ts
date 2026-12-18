import { revalidateTag } from 'next/cache';
import { NextResponse } from 'next/server';

/**
 * T305: the API calls this after a publish so the storefront shows the change within the minute 11 §5.3
 * asks for. It takes the shared secret from the environment and refuses anything without it, because an
 * open revalidate route is a way to make the shop rebuild itself on demand.
 */
export async function POST(request: Request) {
  const secret = process.env.REVALIDATE_SECRET;

  let body: { tags?: string[]; secret?: string };

  try {
    body = (await request.json()) as { tags?: string[]; secret?: string };
  } catch {
    return NextResponse.json({ revalidated: false, error: 'invalid_body' }, { status: 400 });
  }

  if (!secret || body.secret !== secret) {
    return NextResponse.json({ revalidated: false, error: 'unauthorized' }, { status: 401 });
  }

  const tags = (body.tags ?? []).filter((tag) => typeof tag === 'string' && tag.length > 0);

  for (const tag of tags) {
    revalidateTag(tag);
  }

  return NextResponse.json({ revalidated: true, tags, now: Date.now() });
}
