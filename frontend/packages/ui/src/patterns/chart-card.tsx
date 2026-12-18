import type { ReactNode } from 'react';
import { Card, CardTitle } from '../primitives/card';

/** T501: the frame every chart sits in — a title, an optional action, and the chart itself. */
export function ChartCard({
  title,
  action,
  empty,
  children
}: {
  title: string;
  action?: ReactNode;
  empty?: boolean;
  children: ReactNode;
}) {
  return (
    <Card className="flex flex-col gap-3 p-4">
      <div className="flex items-center justify-between">
        <CardTitle>{title}</CardTitle>
        {action}
      </div>
      {empty ? <p className="py-8 text-center text-xs text-content-muted">لا توجد بيانات كافية بعد.</p> : children}
    </Card>
  );
}
