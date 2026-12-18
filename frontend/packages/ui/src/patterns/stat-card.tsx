import type { ReactNode } from 'react';
import { Card } from '../primitives/card';

/**
 * T501: one figure with its label, an optional change against the previous period, and an optional hint.
 * The change is drawn from the sign rather than from a colour the caller picks, so a rise is never red.
 */
export function StatCard({
  label,
  value,
  hint,
  change,
  icon
}: {
  label: string;
  value: string;
  hint?: string;
  change?: number | null;
  icon?: ReactNode;
}) {
  const rising = typeof change === 'number' && change > 0;
  const falling = typeof change === 'number' && change < 0;

  return (
    <Card className="flex flex-col gap-1 p-4">
      <div className="flex items-center justify-between">
        <span className="text-xs text-content-secondary">{label}</span>
        {icon ? <span className="text-content-muted">{icon}</span> : null}
      </div>

      <span className="text-2xl font-bold text-content-primary" data-testid="stat-value">{value}</span>

      <div className="flex items-center gap-2 text-xs">
        {typeof change === 'number' ? (
          <span className={rising ? 'text-success-600' : falling ? 'text-danger-600' : 'text-content-muted'} dir="ltr">
            {rising ? '+' : ''}{change}%
          </span>
        ) : null}
        {hint ? <span className="text-content-muted">{hint}</span> : null}
      </div>
    </Card>
  );
}
