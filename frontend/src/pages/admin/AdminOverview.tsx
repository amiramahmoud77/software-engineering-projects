import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  BadgeDollarSign,
  CalendarCheck2,
  CalendarRange,
  CheckCircle2,
  Clock3,
  Table2,
  UserRound,
  Users,
  XCircle,
} from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { formatDate, formatMoney } from '../../lib/format';
import type { AdminOverview as OverviewData } from '../../lib/types';
import { DailyBarChart, HorizontalBars, StatusDonut } from '../../components/Charts';
import { ReservationStatusBadge } from '../../components/StatusBadge';
import { PageHeader, Spinner, StatCard } from '../../components/ui';

export default function AdminOverview() {
  const { t, lang } = useI18n();
  const [data, setData] = useState<OverviewData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    api
      .get('/admin/overview')
      .then((response) => setData(response.data as OverviewData))
      .catch((requestError) => setError(apiErrorMessage(requestError, lang)))
      .finally(() => setLoading(false));
  }, [lang]);

  if (loading) return <Spinner label={t('common.loading')} />;
  if (error || !data) {
    return <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error || t('common.error')}</div>;
  }

  const { stats, charts, recent } = data;

  const statusLabels: Record<string, string> = {
    CONFIRMED: t('reservations.status.CONFIRMED'),
    COMPLETED: t('reservations.status.COMPLETED'),
    CANCELLED: t('reservations.status.CANCELLED'),
    PENDING: t('reservations.status.PENDING'),
  };

  return (
    <div>
      <PageHeader eyebrow={t('nav.admin')} title={t('admin.overview.title')} subtitle={t('admin.overview.subtitle')} />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label={t('admin.overview.totalReservations')}
          value={stats.totalReservations}
          icon={CalendarRange}
          tone="dark"
          hint={`${stats.upcoming} ${t('admin.overview.upcoming')}`}
        />
        <StatCard label={t('admin.overview.totalCustomers')} value={stats.totalCustomers} icon={Users} />
        <StatCard
          label={t('admin.overview.totalTables')}
          value={stats.totalTables}
          icon={Table2}
          hint={`${stats.availableTables} ${t('admin.overview.availableTables')}`}
        />
        <StatCard label={t('admin.overview.deposits')} value={formatMoney(stats.totalDeposits, lang)} icon={BadgeDollarSign} tone="gold" />
      </div>

      <div className="mt-4 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label={t('admin.overview.confirmed')} value={stats.confirmed} icon={CheckCircle2} />
        <StatCard label={t('admin.overview.completed')} value={stats.completed} icon={CalendarCheck2} />
        <StatCard label={t('admin.overview.cancelled')} value={stats.cancelled} icon={XCircle} />
        <StatCard label={t('admin.overview.activeHolds')} value={stats.activeHolds} icon={Clock3} />
      </div>

      <div className="mt-6 grid gap-5 lg:grid-cols-2">
        <section className="card p-6">
          <h2 className="text-sm font-semibold">{t('admin.overview.daily')}</h2>
          <div className="mt-5">
            <DailyBarChart data={charts.daily} />
          </div>
        </section>

        <section className="card p-6">
          <h2 className="text-sm font-semibold">{t('admin.overview.byStatus')}</h2>
          <div className="mt-5">
            <StatusDonut data={charts.byStatus} labels={statusLabels} />
          </div>
        </section>
      </div>

      <div className="mt-5 grid gap-5 lg:grid-cols-[1fr_1.4fr]">
        <section className="card p-6">
          <h2 className="text-sm font-semibold">{t('admin.overview.byZone')}</h2>
          <div className="mt-5">
            <HorizontalBars
              data={charts.byZone.map((zone) => ({
                label: lang === 'en' ? zone.nameEn || zone.name : zone.name,
                count: zone.count,
              }))}
            />
          </div>
        </section>

        <section className="card overflow-hidden">
          <div className="flex items-center justify-between px-6 py-5">
            <h2 className="text-sm font-semibold">{t('admin.overview.recent')}</h2>
            <Link to="/admin/reservations" className="text-xs font-semibold text-gold-dark hover:text-gold">
              {t('admin.overview.viewAll')}
            </Link>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-start text-sm">
              <thead>
                <tr className="border-y border-cream-200 bg-cream-100/60 text-[11px] uppercase tracking-wider text-ink-600">
                  <th className="px-6 py-3 text-start font-semibold">{t('reservations.reference')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('admin.reservations.customer')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('common.date')}</th>
                  <th className="px-6 py-3 text-start font-semibold">{t('common.status')}</th>
                </tr>
              </thead>
              <tbody>
                {recent.map((reservation) => (
                  <tr key={reservation.id} className="border-b border-cream-200/70 last:border-0">
                    <td className="px-6 py-3">
                      <Link to="/admin/reservations" className="font-mono text-xs font-semibold text-gold-dark hover:underline" dir="ltr">
                        {reservation.bookingReference}
                      </Link>
                    </td>
                    <td className="px-3 py-3">
                      <span className="flex items-center gap-1.5 text-xs">
                        <UserRound size={13} className="text-ink-600/60" />
                        {reservation.user?.name}
                      </span>
                    </td>
                    <td className="px-3 py-3 text-xs text-ink-600">{formatDate(reservation.date, lang)}</td>
                    <td className="px-6 py-3">
                      <ReservationStatusBadge status={reservation.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      </div>
    </div>
  );
}
