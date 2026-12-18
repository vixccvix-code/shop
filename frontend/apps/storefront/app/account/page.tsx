import { AccountScreen } from '@/components/account-screen';
import { accountFetch, hasSession, type Address, type MyOrder, type Profile, type WishlistItem } from '@/lib/account';

export const dynamic = 'force-dynamic';
export const metadata = { title: 'حسابي', robots: { index: false, follow: false } };

/** T407: the customer's own page — profile, addresses, wishlist and orders. */
export default async function AccountPage() {
  if (!(await hasSession())) {
    return <AccountScreen signedIn={false} />;
  }

  const [profile, addresses, wishlist, orders] = await Promise.all([
    accountFetch<Profile>('/me'),
    accountFetch<Address[]>('/me/addresses'),
    accountFetch<WishlistItem[]>('/me/wishlist'),
    accountFetch<MyOrder[]>('/me/orders')
  ]);

  if (profile === null) {
    // A stale cookie is the same as no session.
    return <AccountScreen signedIn={false} />;
  }

  return (
    <AccountScreen
      signedIn
      profile={profile}
      addresses={addresses ?? []}
      wishlist={wishlist ?? []}
      orders={orders ?? []}
    />
  );
}
