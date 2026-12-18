'use client';

import { useRouter } from 'next/navigation';
import { ReportsScreen, type InventoryRow, type ProductRow, type SalesRow } from './reports-screen';

/** The tab and the range both change what the server reads, so both push a new URL rather than filter here. */
export function ReportsRange(props: {
  kind: string;
  from: string | null;
  to: string | null;
  sales: SalesRow[];
  products: ProductRow[];
  inventory: InventoryRow[];
}) {
  const router = useRouter();

  const go = (kind: string, from: string | null, to: string | null) => {
    const params = new URLSearchParams({ kind, ...(from ? { from } : {}), ...(to ? { to } : {}) });

    router.push(`/reports?${params}`);
  };

  return (
    <ReportsScreen
      {...props}
      onKind={(kind) => go(kind, props.from, props.to)}
      onRange={(from, to) => go(props.kind, from, to)}
    />
  );
}
