import { CartPage } from '@/components/cart-page';

export const metadata = { title: 'السلة', robots: { index: false, follow: false } };

/** T401: the cart page. The cart is the client's, so the page is a shell around the same store. */
export default function Page() {
  return <CartPage />;
}
