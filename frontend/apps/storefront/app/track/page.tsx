import { TrackPage } from '@/components/track-page';

export const metadata = { title: 'تتبع الطلب', robots: { index: false, follow: false } };

/** T405: guest tracking by order number and phone. */
export default function Page() {
  return <TrackPage />;
}
