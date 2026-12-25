import { formatShortDate } from '../lib/format';
import { useI18n } from '../lib/i18n';

export function DailyBarChart({ data }: { data: { date: string; count: number }[] }) {
  const { lang } = useI18n();
  const max = Math.max(...data.map((item) => item.count), 1);

  return (
    <div className="flex items-end justify-between gap-2">
      {data.map((item) => (
        <div key={item.date} className="flex flex-1 flex-col items-center justify-end gap-2">
          <span className="text-[11px] font-semibold tabular-nums text-ink-600">{item.count}</span>
          <div
            className="w-full rounded-t-lg bg-gradient-to-t from-gold-dark/80 to-gold transition-all duration-500"
            style={{ height: `${Math.max((item.count / max) * 130, 6)}px` }}
            title={`${item.date}: ${item.count}`}
          />
          <span className="text-[10px] text-ink-600/70">{formatShortDate(item.date, lang)}</span>
        </div>
      ))}
    </div>
  );
}

export function HorizontalBars({ data }: { data: { label: string; count: number }[] }) {
  const max = Math.max(...data.map((item) => item.count), 1);

  if (data.length === 0) {
    return <p className="py-8 text-center text-sm text-ink-600/70">—</p>;
  }

  return (
    <ul className="space-y-4">
      {data.map((item) => (
        <li key={item.label}>
          <div className="mb-1.5 flex items-center justify-between text-xs">
            <span className="font-semibold text-ink-700">{item.label}</span>
            <span className="tabular-nums text-ink-600">{item.count}</span>
          </div>
          <div className="h-2.5 overflow-hidden rounded-full bg-cream-100">
            <div className="h-full rounded-full bg-gold" style={{ width: `${Math.max((item.count / max) * 100, 3)}%` }} />
          </div>
        </li>
      ))}
    </ul>
  );
}

const STATUS_COLORS: Record<string, string> = {
  CONFIRMED: '#3f8f6b',
  COMPLETED: '#3f7f9f',
  CANCELLED: '#c0574f',
  PENDING: '#c9a227',
};

export function StatusDonut({ data, labels }: { data: { status: string; count: number }[]; labels: Record<string, string> }) {
  const total = data.reduce((sum, item) => sum + item.count, 0);
  if (total === 0) {
    return <p className="py-8 text-center text-sm text-ink-600/70">—</p>;
  }

  let offset = 0;
  const radius = 52;
  const circumference = 2 * Math.PI * radius;

  return (
    <div className="flex flex-col items-center gap-6 sm:flex-row">
      <svg viewBox="0 0 140 140" className="h-40 w-40 -rotate-90">
        <circle cx="70" cy="70" r={radius} fill="none" stroke="#ebe3d5" strokeWidth="16" />
        {data.map((item) => {
          const length = (item.count / total) * circumference;
          const dash = `${length} ${circumference - length}`;
          const element = (
            <circle
              key={item.status}
              cx="70"
              cy="70"
              r={radius}
              fill="none"
              stroke={STATUS_COLORS[item.status] || '#bf9a4f'}
              strokeWidth="16"
              strokeDasharray={dash}
              strokeDashoffset={-offset}
              strokeLinecap="butt"
            />
          );
          offset += length;
          return element;
        })}
      </svg>
      <ul className="w-full space-y-2 text-sm">
        {data.map((item) => (
          <li key={item.status} className="flex items-center justify-between gap-3">
            <span className="flex items-center gap-2">
              <span className="h-2.5 w-2.5 rounded-full" style={{ background: STATUS_COLORS[item.status] || '#bf9a4f' }} />
              <span className="text-ink-700">{labels[item.status] || item.status}</span>
            </span>
            <span className="tabular-nums text-ink-600">
              {item.count} · {Math.round((item.count / total) * 100)}%
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
