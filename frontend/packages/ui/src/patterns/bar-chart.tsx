/**
 * T501: a bar chart with its labels underneath. Bars are sized against the largest value, so a quiet day
 * still shows as a bar rather than disappearing.
 */
export type BarPoint = { label: string; value: number };

export function BarChart({ points, height = 140, format }: { points: BarPoint[]; height?: number; format?: (value: number) => string }) {
  if (points.length === 0) {
    return <p className="py-8 text-center text-xs text-content-muted">لا توجد بيانات كافية بعد.</p>;
  }

  const max = Math.max(...points.map((point) => point.value), 1);

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-stretch gap-1" style={{ height }} dir="ltr">
        {points.map((point) => (
          <div key={point.label} className="flex h-full flex-1 flex-col justify-end gap-1" title={`${point.label}: ${format ? format(point.value) : point.value}`}>
            <span className="text-center text-[9px] text-content-muted">{point.value === 0 ? '' : format ? format(point.value) : point.value}</span>
            <div className="w-full rounded-t-sm bg-brand-500" style={{ height: `${Math.max((point.value / max) * 100, 2)}%` }} />
          </div>
        ))}
      </div>

      <div className="flex gap-1" dir="ltr">
        {points.map((point) => (
          <span key={point.label} className="flex-1 text-center text-[9px] text-content-secondary">{point.label}</span>
        ))}
      </div>
    </div>
  );
}
