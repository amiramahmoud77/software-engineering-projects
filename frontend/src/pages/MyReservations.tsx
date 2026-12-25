import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { CalendarCheck, CalendarDays, Clock3, MapPin, Ticket, Users } from 'lucide-react';
import { api, apiErrorMessage } from '../lib/api';
import { useI18n } from '../lib/i18n';
import { useSite } from '../context/SiteContext';
import { useToast } from '../context/ToastContext';
import { formatDate, formatMoney, isUpcoming } from '../lib/format';
import type { Reservation } from '../lib/types';
import { PaymentStatusBadge, ReservationStatusBadge } from '../components/StatusBadge';
import { Button, EmptyState, Modal, PageHeader, Spinner } from '../components/ui';

type Tab = 'upcoming' | 'past' | 'all';

export default function MyReservations() {
  const { t, lang } = useI18n();
  const { settings } = useSite();
  const toast = useToast();
  const [reservations, setReservations] = useState<Reservation[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [tab, setTab] = useState<Tab>('upcoming');
  const [cancelTarget, setCancelTarget] = useState<Reservation | null>(null);
  const [cancelling, setCancelling] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const response = await api.get('/bookings/reservations');
      setReservations(response.data.reservations as Reservation[]);
      setError('');
    } catch (requestError) {
      setError(apiErrorMessage(requestError, lang));
    } finally {
      setLoading(false);
    }
  }, [lang]);

  useEffect(() => {
    load();
  }, [load]);

  const filtered = useMemo(() => {
    if (tab === 'all') return reservations;
    return reservations.filter((reservation) => {
      const upcoming = isUpcoming(reservation.date, reservation.timeSlot.endTime) && reservation.status !== 'CANCELLED';
      return tab === 'upcoming' ? upcoming : !upcoming;
    });
  }, [reservations, tab]);

  const confirmCancel = async () => {
    if (!cancelTarget) return;
    setCancelling(true);
    try {
      await api.post(`/bookings/reservations/${cancelTarget.id}/cancel`);
      toast.success(t('reservations.cancelled'));
      setCancelTarget(null);
      await load();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setCancelling(false);
    }
  };

  const tabs: { key: Tab; label: string }[] = [
    { key: 'upcoming', label: t('reservations.tab.upcoming') },
    { key: 'past', label: t('reservations.tab.past') },
    { key: 'all', label: t('reservations.tab.all') },
  ];

  return (
    <div className="container-page py-12">
      <PageHeader eyebrow={t('nav.reservations')} title={t('reservations.title')} subtitle={t('reservations.subtitle')} />

      <div className="mb-6 flex gap-2 rounded-xl bg-cream-100 p-1 sm:w-fit">
        {tabs.map((item) => (
          <button
            key={item.key}
            type="button"
            onClick={() => setTab(item.key)}
            className={`flex-1 rounded-lg px-5 py-2 text-sm font-semibold transition sm:flex-none ${
              tab === item.key ? 'bg-white text-ink shadow-soft' : 'text-ink-600'
            }`}
          >
            {item.label}
          </button>
        ))}
      </div>

      {loading ? (
        <Spinner label={t('common.loading')} />
      ) : error ? (
        <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
      ) : filtered.length === 0 ? (
        <EmptyState
          icon={CalendarCheck}
          title={t('reservations.empty')}
          action={
            <Link to="/booking" className="btn-primary">
              {t('reservations.emptyAction')}
            </Link>
          }
        />
      ) : (
        <div className="space-y-4">
          {filtered.map((reservation) => {
            const zoneName =
              lang === 'en' ? reservation.table.zone.nameEn || reservation.table.zone.name : reservation.table.zone.name;
            const canCancel =
              reservation.status === 'CONFIRMED' && isUpcoming(reservation.date, reservation.timeSlot.startTime);

            return (
              <article key={reservation.id} className="card flex flex-col gap-5 p-5 sm:flex-row sm:items-center">
                <img
                  src={reservation.table.image || '/images/table-1.jpg'}
                  alt=""
                  className="h-32 w-full rounded-xl object-cover sm:h-24 sm:w-32"
                  loading="lazy"
                />
                <div className="flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="flex items-center gap-1.5 text-xs font-semibold text-gold-dark">
                      <Ticket size={13} />
                      <span dir="ltr">{reservation.bookingReference}</span>
                    </span>
                    <ReservationStatusBadge status={reservation.status} />
                    <PaymentStatusBadge status={reservation.payment?.paymentStatus} />
                  </div>
                  <h3 className="mt-2 text-base font-semibold">
                    {t('common.table')} {reservation.table.tableNumber} · {zoneName}
                  </h3>
                  <div className="mt-2 flex flex-wrap gap-x-5 gap-y-1.5 text-xs text-ink-600">
                    <span className="flex items-center gap-1.5">
                      <CalendarDays size={13} /> {formatDate(reservation.date, lang)}
                    </span>
                    <span className="flex items-center gap-1.5">
                      <Clock3 size={13} /> {reservation.timeSlot.startTime} - {reservation.timeSlot.endTime}
                    </span>
                    <span className="flex items-center gap-1.5">
                      <Users size={13} /> {reservation.guests} {t('common.guest')}
                    </span>
                    <span className="flex items-center gap-1.5">
                      <MapPin size={13} /> {zoneName}
                    </span>
                  </div>
                </div>

                <div className="flex items-center justify-between gap-3 sm:flex-col sm:items-end">
                  <p className="text-sm font-bold tabular-nums">{formatMoney(reservation.finalAmount, lang)}</p>
                  <div className="flex gap-2">
                    <Link to={`/reservations/${reservation.id}`} className="btn-outline btn-sm">
                      {t('common.details')}
                    </Link>
                    {canCancel ? (
                      <Button variant="ghost" size="sm" onClick={() => setCancelTarget(reservation)} className="text-red-600 hover:bg-red-50">
                        {t('reservations.cancel')}
                      </Button>
                    ) : null}
                  </div>
                </div>
              </article>
            );
          })}
        </div>
      )}

      <Modal
        open={Boolean(cancelTarget)}
        title={t('reservations.cancelConfirm')}
        onClose={() => setCancelTarget(null)}
        footer={
          <>
            <Button variant="outline" onClick={() => setCancelTarget(null)}>
              {t('common.close')}
            </Button>
            <Button variant="danger" loading={cancelling} onClick={confirmCancel}>
              {t('reservations.cancel')}
            </Button>
          </>
        }
      >
        <p className="text-sm leading-7 text-ink-600">{t('reservations.cancelNote', { hours: settings.cancellationHours })}</p>
        {cancelTarget ? (
          <div className="mt-4 rounded-xl bg-cream-100 p-4 text-sm">
            <p className="font-semibold" dir="ltr">
              {cancelTarget.bookingReference}
            </p>
            <p className="mt-1 text-ink-600">
              {formatDate(cancelTarget.date, lang)} · {cancelTarget.timeSlot.startTime} · {t('common.table')}{' '}
              {cancelTarget.table.tableNumber}
            </p>
          </div>
        ) : null}
      </Modal>
    </div>
  );
}
