import { Link } from 'react-router-dom';
import { Armchair, ArrowLeft, ArrowRight, Users } from 'lucide-react';
import type { RestaurantTable } from '../lib/types';
import { formatMoney } from '../lib/format';
import { useI18n } from '../lib/i18n';

export function TableCard({ table, date, slotId, guests, onSelect }: { table: RestaurantTable; date?: string; slotId?: number; guests?: number; onSelect?: () => void }) {
  const { t, lang, dir } = useI18n();
  const available = table.status === 'AVAILABLE' && table.available !== false;
  const zoneName = lang === 'en' ? table.zone.nameEn || table.zone.name : table.zone.name;

  const params = new URLSearchParams();
  params.set('tableId', String(table.id));
  if (date) params.set('date', date);
  if (slotId) params.set('slotId', String(slotId));
  if (guests) params.set('guests', String(guests));

  const statusLabel =
    table.status === 'MAINTENANCE'
      ? t('tables.maintenance')
      : table.status === 'INACTIVE'
        ? t('tables.inactive')
        : available
          ? t('tables.available')
          : t('tables.unavailable');

  const badgeTone = available ? 'bg-emerald-50 text-emerald-700' : table.status === 'AVAILABLE' ? 'bg-red-50 text-red-700' : 'bg-amber-50 text-amber-700';
  const Arrow = dir === 'rtl' ? ArrowLeft : ArrowRight;

  return (
    <article className="group card overflow-hidden">
      <div className="relative h-40 overflow-hidden">
        <img
          src={table.image || table.zone.image || '/images/table-1.jpg'}
          alt={`${t('common.tableNumber')} ${table.tableNumber}`}
          className="h-full w-full object-cover transition duration-500 group-hover:scale-105"
          loading="lazy"
        />
        <span className={`absolute top-3 start-3 badge ${badgeTone}`}>{statusLabel}</span>
        <span className="absolute bottom-3 end-3 rounded-full bg-ink/80 px-3 py-1 text-[11px] font-semibold text-cream">{zoneName}</span>
      </div>

      <div className="p-5">
        <div className="flex items-start justify-between gap-3">
          <h3 className="text-lg font-semibold">
            {t('common.table')} {table.tableNumber}
          </h3>
          <span className="flex items-center gap-1.5 text-xs text-ink-600">
            <Users size={14} />
            {table.capacity} {t('common.guest')}
          </span>
        </div>

        <div className="mt-3 flex items-center justify-between border-t border-cream-200 pt-3">
          <div>
            <p className="text-[11px] text-ink-600/70">{t('common.deposit')}</p>
            <p className="text-sm font-semibold tabular-nums">{formatMoney(table.deposit, lang)}</p>
          </div>
          {available && onSelect ? (
            <button type="button" onClick={onSelect} className="btn btn-sm bg-ink text-cream hover:bg-ink-800">
              <Armchair size={14} />
              {t('tables.book')}
              <Arrow size={14} />
            </button>
          ) : available ? (
            <Link to={`/booking?${params.toString()}`} className="btn btn-sm bg-ink text-cream hover:bg-ink-800">
              <Armchair size={14} />
              {t('tables.book')}
              <Arrow size={14} />
            </Link>
          ) : (
            <span className="btn btn-sm cursor-not-allowed border border-cream-300 text-ink-600/50">{t('tables.unavailable')}</span>
          )}
        </div>
      </div>
    </article>
  );
}
