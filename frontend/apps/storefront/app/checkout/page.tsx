import { CheckoutPage } from '@/components/checkout-page';

export const metadata = { title: 'إتمام الطلب', robots: { index: false, follow: false } };

/** T405: the checkout. The cart is the client's, so the page is a shell around the same store. */
export default function Page() {
  return <CheckoutPage />;
}
