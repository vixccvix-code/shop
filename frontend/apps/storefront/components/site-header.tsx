import Link from 'next/link';
import { MegaMenu } from './mega-menu';
import { SearchBox } from './search-box';
import { CartButton } from './cart-button';
import { hasSession } from '@/lib/account';
import { menuHref, type CategoryNode, type MenuNode } from '@/lib/catalog';
import type { PublicIdentity } from '@/lib/theme';

/**
 * 04 §1: sticky, three bars on desktop, the compact form on mobile. It reads the customer's session so the
 * top strip says حسابي to someone signed in rather than offering them a login they do not need.
 */
export async function SiteHeader({ identity, categories, menu }: { identity: PublicIdentity; categories: CategoryNode[]; menu: MenuNode[] }) {
  const signedIn = await hasSession();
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
              {signedIn ? 'حسابي' : 'تسجيل الدخول'}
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

        <div className="hidden flex-1 md:block">
          <SearchBox placeholder="ابحث عن منتج أو قسم" />
        </div>

        <div className="ms-auto flex items-center gap-4 text-sm text-content-secondary">
          <Link href="/wishlist" className="hover:text-brand-600">
            المفضلة
          </Link>
          <CartButton />
        </div>
      </div>

      {/* Category bar, desktop only; the mobile form is the drawer in the bottom nav. */}
      <div className="hidden border-t border-border md:block">
        <div className="mx-auto flex max-w-[1320px] items-center gap-2 px-4 py-1">
          <MegaMenu categories={categories} />
          {/* T306: the header links come from the admin's menu, not from the code. */}
          {menu.map((item) => (
            <a
              key={item.id}
              href={menuHref(item)}
              className="rounded-md px-3 py-2 text-sm text-content-secondary hover:bg-brand-50"
            >
              {item.labelAr}
            </a>
          ))}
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
        <SearchBox placeholder="ابحث" compact />
      </div>
    </header>
  );
}
