import type { ReactNode } from 'react';

/**
 * T501: one observation about the shop, with the number that supports it. The tone is a hint for the icon
 * and the border, not a colour the caller chooses freely.
 */
export function InsightPanel({
  title,
  detail,
  tone = 'default',
  action
}: {
  title: string;
  detail?: string;
  tone?: 'default' | 'success' | 'warning' | 'danger';
  action?: ReactNode;
}) {
  const border = {
    default: 'border-border',
    success: 'border-success-500/40',
    warning: 'border-warning-500/40',
    danger: 'border-danger-500/40'
  }[tone];

  return (
    <div className={`flex items-start gap-2 rounded-md border ${border} bg-surface p-3`}>
      <div className="flex flex-1 flex-col gap-0.5">
        <span className="text-sm text-content-primary">{title}</span>
        {detail ? <span className="text-xs text-content-secondary">{detail}</span> : null}
      </div>
      {action}
    </div>
  );
}
