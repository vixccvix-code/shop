/**
 * T501: a donut drawn as SVG arcs. No chart library, so no licence to reason about and nothing to keep
 * updated; the arc maths is the whole implementation.
 */
export type DonutSlice = { label: string; value: number; color: string };

const TAU = Math.PI * 2;

function arcPath(startFraction: number, endFraction: number, radius: number, inner: number): string {
  const start = startFraction * TAU - Math.PI / 2;
  const end = endFraction * TAU - Math.PI / 2;
  const large = end - start > Math.PI ? 1 : 0;

  const x1 = 50 + radius * Math.cos(start);
  const y1 = 50 + radius * Math.sin(start);
  const x2 = 50 + radius * Math.cos(end);
  const y2 = 50 + radius * Math.sin(end);
  const x3 = 50 + inner * Math.cos(end);
  const y3 = 50 + inner * Math.sin(end);
  const x4 = 50 + inner * Math.cos(start);
  const y4 = 50 + inner * Math.sin(start);

  return `M ${x1} ${y1} A ${radius} ${radius} 0 ${large} 1 ${x2} ${y2} L ${x3} ${y3} A ${inner} ${inner} 0 ${large} 0 ${x4} ${y4} Z`;
}

export function DonutChart({ slices, centerLabel, centerValue }: { slices: DonutSlice[]; centerLabel?: string; centerValue?: string }) {
  const total = slices.reduce((sum, slice) => sum + slice.value, 0);

  if (total <= 0) {
    return <p className="py-8 text-center text-xs text-content-muted">لا توجد بيانات كافية بعد.</p>;
  }

  let cursor = 0;

  return (
    <div className="flex items-center gap-4">
      <svg viewBox="0 0 100 100" className="h-32 w-32" role="img" aria-label={slices.map((slice) => `${slice.label}: ${slice.value}`).join(', ')}>
        {slices.length === 1 && slices[0] ? (
          // One slice is the whole circle, and an arc from 0 to 1 is a path that starts and ends at the same
          // point — drawn as a ring instead, which is what a full donut actually is.
          <circle cx="50" cy="50" r="38" fill="none" stroke={slices[0].color} strokeWidth="16" />
        ) : (
          slices.map((slice) => {
            const start = cursor / total;
            cursor += slice.value;
            const end = cursor / total;

            return <path key={slice.label} d={arcPath(start, end, 46, 30)} fill={slice.color} />;
          })
        )}

        {centerValue ? (
          <text x="50" y="49" textAnchor="middle" className="fill-content-primary" style={{ fontSize: 11, fontWeight: 700 }}>
            {centerValue}
          </text>
        ) : null}
        {centerLabel ? (
          <text x="50" y="60" textAnchor="middle" className="fill-content-secondary" style={{ fontSize: 6 }}>
            {centerLabel}
          </text>
        ) : null}
      </svg>

      <ul className="flex flex-col gap-1 text-xs">
        {slices.map((slice) => (
          <li key={slice.label} className="flex items-center gap-2">
            <span className="h-2 w-2 rounded-full" style={{ backgroundColor: slice.color }} />
            <span className="text-content-secondary">{slice.label}</span>
            <span className="ms-auto font-semibold text-content-primary">{slice.value}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
