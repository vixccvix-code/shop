/** T501: an ordered list of what happened, newest last, each with a dot and an optional time. */
export type TimelineEntry = { title: string; detail?: string; time?: string; tone?: 'default' | 'success' | 'warning' | 'danger' };

const TONE: Record<string, string> = {
  default: 'bg-neutral-400',
  success: 'bg-success-500',
  warning: 'bg-warning-500',
  danger: 'bg-danger-500'
};

export function Timeline({ entries }: { entries: TimelineEntry[] }) {
  if (entries.length === 0) {
    return <p className="py-6 text-center text-xs text-content-muted">لا يوجد سجل بعد.</p>;
  }

  return (
    <ol className="flex flex-col gap-3">
      {entries.map((entry, index) => (
        <li key={`${entry.title}-${index}`} className="flex gap-3">
          <span className={`mt-1.5 h-2 w-2 shrink-0 rounded-full ${TONE[entry.tone ?? 'default']}`} />
          <div className="flex flex-1 flex-col">
            <span className="text-sm text-content-primary">{entry.title}</span>
            {entry.detail ? <span className="text-xs text-content-secondary">{entry.detail}</span> : null}
          </div>
          {entry.time ? <span className="text-[10px] text-content-muted" dir="ltr">{entry.time}</span> : null}
        </li>
      ))}
    </ol>
  );
}
