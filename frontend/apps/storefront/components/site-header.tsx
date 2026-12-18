import Link from 'next/link';
import { MegaMenu } from './mega-menu';
import type { CategoryNode } from '@/lib/catalog';
import type { PublicIdentity } from '@/lib/theme';

/** 04 §1: sticky, three bars on desktop, the compact form on mobile. */
export function SiteHeader({ identity, categories }: { identity: PublicIdentity; categories: CategoryNode[] }) {
  const wordmark = (
    <span className="text-lg font-bold text-content-primary">{identity.storeName}</span>
  );

  return (
    <header className="sticky top-0 z-30 border-b border-border bg-surface">
      {/* Top strip: delivery area, language, sign in. */}
      <div className="hidden border-b border-border bg-page md:block">
        <div className="mx-auto flex max-w-[1320px] items-center justify-between px-4 py-1.5 text-xs text-content-secondary">
          <span>التوصيل إلى: القاهرة والجيزة</span>
          <div className="flex items-center gap-4">
            <span>العربية</span>
            <Link href="/account" className="hover:text-brand-600">
              تسجيل الدخول
            </Link>
          </div>
        </div>
      </div>

      <div className="mx-auto flex max-w-[1320px] items-center gap-4 px-4 py-3">
        <Link href="/" className="flex items-center gap-2" aria-label={identity.storeName}>
          {identity.logoUrl ? (
            <img src={identity.logoUrl} alt={identity.storeName} className="h-8 md:h-10" />
          ) : (
            wordmark
          )}
        </Link>

        <form action="/search" className="hidden flex-1 items-center md:flex">
          <div className="flex w-full items-center gap-2 rounded-full border border-border bg-page px-4 py-2">
            <span aria-hidden className="text-content-muted">⌕</span>
            <input
              name="q"
              placeholder="ابحث عن منتج أو قسم"
              className="w-full bg-transparent text-sm outline-none placeholder:text-content-muted"
            />
          </div>
        </form>

        <div className="ms-auto flex items-center gap-4 text-sm text-content-secondary">
          <Link href="/wishlist" className="hover:text-brand-600">
            المفضلة
          </Link>
          <Link href="/cart" className="flex items-center gap-1 hover:text-brand-600">
            السلة
            <span className="rounded-full bg-brand-600 px-1.5 text-[10px] font-semibold text-white">0</span>
          </Link>
        </div>
      </div>

      {/* Category bar, desktop only; the mobile form is the drawer in the bottom nav. */}
      <div className="hidden border-t border-border md:block">
        <div className="mx-auto flex max-w-[1320px] items-center gap-2 px-4 py-1">
          <MegaMenu categories={categories} />
          <Link href="/offers" className="rounded-md px-3 py-2 text-sm text-content-secondary hover:bg-brand-50">
            عروض اليوم
          </Link>
          <Link href="/new" className="rounded-md px-3 py-2 text-sm text-content-secondary hover:bg-brand-50">
            وصل حديثًا
          </Link>
          {categories.slice(0, 6).map((category) => (
            <Link
              key={category.id}
              href={`/c/${category.slug}`}
              className="rounded-md px-3 py-2 text-sm text-content-secondary hover:bg-brand-50"
            >
              {category.nameAr}
            </Link>
          ))}
        </div>
      </div>

      {/* Mobile: search under the compact bar (04 §1.5). */}
      <div className="border-t border-border px-4 py-2 md:hidden">
        <form action="/search" className="flex items-center gap-2 rounded-full border border-border bg-page px-3 py-1.5">
          <span aria-hidden className="text-content-muted">⌕</span>
          <input name="q" placeholder="ابحث" className="w-full bg-transparent text-sm outline-none" />
        </form>
      </div>
    </header>
  );
}
