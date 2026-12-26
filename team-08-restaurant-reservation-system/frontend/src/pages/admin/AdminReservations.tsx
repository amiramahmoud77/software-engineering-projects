import { useCallback, useEffect, useState } from 'react';
import { Eye, RefreshCw, Search } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { useToast } from '../../context/ToastContext';
import { formatDate, formatDateTime, formatMoney } from '../../lib/format';
import type { Reservation } from '../../lib/types';
import { PaymentStatusBadge, ReservationStatusBadge } from '../../components/StatusBadge';
import { Button, Field, Input, Modal, PageHeader, Select, Spinner } from '../../components/ui';

type Response = { reservations: Reservation[]; total: number; page: number; pages: number };

export default function AdminReservations() {
  const { t, lang } = useI18n();
  const toast = useToast();
  const [data, setData] = useState<Response | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [status, setStatus] = useState('ALL');
  const [date, setDate] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<Reservation | null>(null);
  const [updating, setUpdating] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const response = await api.get('/admin/reservations', {
        params: { status, date: date || undefined, q: search || undefined, page, pageSize: 12 },
      });
      setData(response.data as Response);
      setError('');
    } catch (requestError) {
      setError(apiErrorMessage(requestError, lang));
    } finally {
      setLoading(false);
    }
  }, [status, date, search, page, lang]);

  useEffect(() => {
    load();
  }, [load]);

  const changeStatus = async (reservation: Reservation, next: string) => {
    setUpdating(true);
    try {
      const response = await api.patch(`/admin/reservations/${reservation.id}/status`, { status: next });
      setSelected(response.data.reservation as Reservation);
      toast.success(t('admin.reservations.statusUpdated'));
      await load();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setUpdating(false);
    }
  };

  const nextActions = (reservation: Reservation) => {
    if (reservation.status === 'CONFIRMED') return ['COMPLETED', 'CANCELLED'];
    if (reservation.status === 'PENDING') return ['CONFIRMED', 'CANCELLED'];
    return [];
  };

  return (
    <div>
      <PageHeader eyebrow={t('nav.admin')} title={t('admin.reservations.title')} subtitle={t('admin.reservations.subtitle')} />

      <div className="card p-5">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <Field label={t('common.status')}>
            <Select
              value={status}
              onChange={(event) => {
                setStatus(event.target.value);
                setPage(1);
              }}
            >
              <option value="ALL">{t('common.all')}</option>
              <option value="CONFIRMED">{t('reservations.status.CONFIRMED')}</option>
              <option value="COMPLETED">{t('reservations.status.COMPLETED')}</option>
              <option value="CANCELLED">{t('reservations.status.CANCELLED')}</option>
            </Select>
          </Field>

          <Field label={t('common.date')}>
            <Input
              type="date"
              value={date}
              onChange={(event) => {
                setDate(event.target.value);
                setPage(1);
              }}
            />
          </Field>

          <Field label={t('common.search')}>
            <div className="relative">
              <Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-ink-600/50" />
              <Input
                className="ps-9"
                value={search}
                placeholder={t('admin.reservations.search')}
                onChange={(event) => {
                  setSearch(event.target.value);
                  setPage(1);
                }}
              />
            </div>
          </Field>

          <div className="flex items-end">
            <Button variant="outline" onClick={load} icon={RefreshCw} className="w-full">
              {t('common.search')}
            </Button>
          </div>
        </div>
      </div>

      {loading ? (
        <Spinner label={t('common.loading')} />
      ) : error ? (
        <div className="mt-5 rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
      ) : !data || data.reservations.length === 0 ? (
        <p className="mt-8 rounded-xl border border-dashed border-cream-300 px-6 py-10 text-center text-sm text-ink-600">
          {t('admin.reservations.empty')}
        </p>
      ) : (
        <>
          <div className="mt-5 card overflow-x-auto">
            <table className="w-full min-w-[900px] text-sm">
              <thead>
                <tr className="border-b border-cream-200 bg-cream-100/60 text-[11px] uppercase tracking-wider text-ink-600">
                  <th className="px-5 py-3 text-start font-semibold">{t('reservations.reference')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('admin.reservations.customer')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('common.table')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('common.date')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('common.time')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('admin.reservations.amount')}</th>
                  <th className="px-3 py-3 text-start font-semibold">{t('common.status')}</th>
                  <th className="px-5 py-3 text-end font-semibold">{t('common.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {data.reservations.map((reservation) => (
                  <tr key={reservation.id} className="border-b border-cream-200/70 last:border-0 hover:bg-cream-100/40">
                    <td className="px-5 py-3 font-mono text-xs font-semibold" dir="ltr">
                      {reservation.bookingReference}
                    </td>
                    <td className="px-3 py-3">
                      <p className="text-sm font-semibold">{reservation.user?.name}</p>
                      <p className="text-[11px] text-ink-600/70" dir="ltr">
                        {reservation.user?.phone}
                      </p>
                    </td>
                    <td className="px-3 py-3 text-xs">
                      {t('common.table')} {reservation.table.tableNumber}
                    </td>
                    <td className="px-3 py-3 text-xs">{formatDate(reservation.date, lang)}</td>
                    <td className="px-3 py-3 text-xs tabular-nums">{reservation.timeSlot.startTime}</td>
                    <td className="px-3 py-3 text-xs tabular-nums">{formatMoney(reservation.finalAmount, lang)}</td>
                    <td className="px-3 py-3">
                      <div className="flex flex-col items-start gap-1">
                        <ReservationStatusBadge status={reservation.status} />
                        <PaymentStatusBadge status={reservation.payment?.paymentStatus} />
                      </div>
                    </td>
                    <td className="px-5 py-3 text-end">
                      <Button variant="ghost" size="sm" icon={Eye} onClick={() => setSelected(reservation)}>
                        {t('common.details')}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="mt-4 flex items-center justify-between gap-3 text-xs text-ink-600">
            <span>{t('admin.reservations.page', { page: data.page, pages: data.pages })}</span>
            <div className="flex gap-2">
              <Button variant="outline" size="sm" disabled={data.page <= 1} onClick={() => setPage((value) => value - 1)}>
                {t('admin.reservations.prev')}
              </Button>
              <Button variant="outline" size="sm" disabled={data.page >= data.pages} onClick={() => setPage((value) => value + 1)}>
                {t('admin.reservations.next')}
              </Button>
            </div>
          </div>
        </>
      )}

      <Modal open={Boolean(selected)} title={t('reservations.details.title')} onClose={() => setSelected(null)} wide>
        {selected ? (
          <div className="space-y-4">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-mono text-sm font-bold" dir="ltr">
                {selected.bookingReference}
              </span>
              <ReservationStatusBadge status={selected.status} />
              <PaymentStatusBadge status={selected.payment?.paymentStatus} />
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <div className="rounded-xl bg-cream-100 p-4">
                <p className="text-[11px] text-ink-600">{t('admin.reservations.customer')}</p>
                <p className="mt-1 text-sm font-semibold">{selected.user?.name}</p>
                <p className="text-[11px] text-ink-600/80" dir="ltr">
                  {selected.user?.phone} · {selected.user?.email}
                </p>
              </div>
              <div className="rounded-xl bg-cream-100 p-4">
                <p className="text-[11px] text-ink-600">{t('common.table')}</p>
                <p className="mt-1 text-sm font-semibold">
                  {selected.table.tableNumber} ·{' '}
                  {lang === 'en' ? selected.table.zone.nameEn || selected.table.zone.name : selected.table.zone.name}
                </p>
                <p className="text-[11px] text-ink-600/80">
                  {selected.guests} {t('common.guest')} · {selected.table.capacity} {t('common.capacity')}
                </p>
              </div>
              <div className="rounded-xl bg-cream-100 p-4">
                <p className="text-[11px] text-ink-600">{t('common.date')}</p>
                <p className="mt-1 text-sm font-semibold">{formatDate(selected.date, lang)}</p>
                <p className="text-[11px] text-ink-600/80">
                  {selected.timeSlot.startTime} - {selected.timeSlot.endTime}
                </p>
              </div>
              <div className="rounded-xl bg-cream-100 p-4">
                <p className="text-[11px] text-ink-600">{t('admin.reservations.amount')}</p>
                <p className="mt-1 text-sm font-semibold tabular-nums">{formatMoney(selected.finalAmount, lang)}</p>
                <p className="text-[11px] text-ink-600/80">
                  {t('booking.summary.total')} {formatMoney(selected.totalAmount, lang)}
                  {selected.discountAmount ? ` · ${t('common.discount')} ${formatMoney(selected.discountAmount, lang)}` : ''}
                </p>
              </div>
            </div>

            <div className="rounded-xl border border-cream-200 p-4 text-xs text-ink-600">
              <p>
                {t('reservations.details.created')}:{' '}
                <span className="font-semibold text-ink">{formatDateTime(selected.createdAt, lang)}</span>
              </p>
              <p className="mt-1">
                {t('reservations.details.transaction')}:{' '}
                <span className="font-mono" dir="ltr">
                  {selected.payment?.transactionReference || '—'}
                </span>
              </p>
            </div>

            {nextActions(selected).length > 0 ? (
              <div>
                <p className="mb-2 text-xs font-semibold text-ink-600">{t('admin.reservations.changeStatus')}</p>
                <div className="flex flex-wrap gap-2">
                  {nextActions(selected).map((next) => (
                    <Button
                      key={next}
                      size="sm"
                      variant={next === 'CANCELLED' ? 'danger' : 'primary'}
                      loading={updating}
                      onClick={() => changeStatus(selected, next)}
                    >
                      {t(`reservations.status.${next}` as never)}
                    </Button>
                  ))}
                </div>
              </div>
            ) : null}
          </div>
        ) : null}
      </Modal>
    </div>
  );
}
