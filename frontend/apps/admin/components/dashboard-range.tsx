'use client';

import { useRouter } from 'next/navigation';
import { DashboardScreen, type Insight, type RecentOrder, type SalesPoint, type StatusSlice, type Summary, type TopProduct } from './dashboard-screen';

/** The range switch re-asks the server for the sales series rather than slicing what is already there. */
export function DashboardRange(props: {
  range: string;
  summary: Summary;
  sales: SalesPoint[];
  statuses: StatusSlice[];
  topProducts: TopProduct[];
  recentOrders: RecentOrder[];
  insights: Insight[];
}) {
  const router = useRouter();

  return <DashboardScreen {...props} onRange={(range) => router.push(`/?range=${range}`)} />;
}
