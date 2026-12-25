import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, Mail, Phone } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { formatDate, formatDateTime, formatMoney } from '../../lib/format';
import type { Reservation } from '../../lib/types';
import { PaymentStatusBadge, ReservationStatusBadge } from '../../components/StatusBadge';
import { PageHeader, Spinner } from '../../components/ui';

type CustomerDetail = {
  id: number;
  name: string;
  email: string;
  phone: string;
  createdAt: string;
  reservations: Reservation[];
};

export default function AdminCustomerDetail() {
  const { id } = useParams();
  const { t, lang } = useI18n();
  const [customer, setCustomer] = useState<CustomerDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    api
      .get(`/admin/customers/${id}`)
      .then((response) => setCustomer(response.data.customer as CustomerDetail))
      .catch((requestError) => setError(apiErrorMessage(requestError, lang)))
      .finally(() => setLoading(false));
  }, [id, lang]);

  if (loading) return <Spinner label={t('common.loading')} />;
  if (!customer) {
    return <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error || t('common.error')}</div>;
  }

  const totalSpent = customer.reservations
    .filter((reservation) => reservation.payment?.paymentStatus === 'SUCCESSFUL')
    .reduce((sum, reservation) => sum + reservation.finalAmount, 0);

  return (
    <div>
      <Link to="/admin/customers" className="mb-5 inline-flex items-center gap-1.5 text-sm font-semibold text-ink-600 hover:text-gold-dark">
        <ArrowLeft size={15} className="rtl:rotate-180" />
        {t('admin.customers.title')}
      </Link>

      <PageHeader eyebrow={t('admin.customers.title')} title={customer.name} subtitle={t('admin.customers.history')} />

      <div className="grid gap-4 sm:grid-cols-3">
        <div className="card p-5">
          <p className="text-[11px] text-ink-600">{t('profile.email')}</p>
          <p className="mt-1 flex items-center gap-2 text-sm font-semibold" dir="ltr">
            <Mail size={14} className="text-gold-dark" />
            {customer.email}
          </p>
        </div>
        <div className="card p-5">
          <p className="text-[11px] text-ink-600">{t('profile.phone')}</p>
          <p className="mt-1 flex items-center gap-2 text-sm font-semibold" dir="ltr">
            <Phone size={14} className="text-gold-dark" />
            {customer.phone}
          </p>
        </div>
        <div className="card p-5">
          <p className="text-[11px] text-ink-600">{t('admin.customers.joined')}</p>
          <p className="mt-1 text-sm font-semibold">{formatDateTime(customer.createdAt, lang)}</p>
          <p className="mt-1 text-[11px] text-ink-600/70">
            {customer.reservations.length} {t('admin.customers.count')} · {formatMoney(totalSpent, lang)}
          </p>
        </div>
      </div>

      <div className="mt-6 card overflow-x-auto">
        <table className="w-full min-w-[760px] text-sm">
          <thead>
            <tr className="border-b border-cream-200 bg-cream-100/60 text-[11px] uppercase tracking-wider text-ink-600">
              <th className="px-5 py-3 text-start font-semibold">{t('reservations.reference')}</th>
              <th className="px-3 py-3 text-start font-semibold">{t('common.table')}</th>
              <th className="px-3 py-3 text-start font-semibold">{t('common.date')}</th>
              <th className="px-3 py-3 text-start font-semibold">{t('common.time')}</th>
              <th className="px-3 py-3 text-start font-semibold">{t('admin.reservations.amount')}</th>
              <th className="px-5 py-3 text-start font-semibold">{t('common.status')}</th>
            </tr>
          </thead>
          <tbody>
            {customer.reservations.map((reservation) => (
              <tr key={reservation.id} className="border-b border-cream-200/70 last:border-0">
                <td className="px-5 py-3 font-mono text-xs" dir="ltr">
                  {reservation.bookingReference}
                </td>
                <td className="px-3 py-3 text-xs">
                  {reservation.table.tableNumber} ·{' '}
                  {lang === 'en' ? reservation.table.zone.nameEn || reservation.table.zone.name : reservation.table.zone.name}
                </td>
                <td className="px-3 py-3 text-xs">{formatDate(reservation.date, lang)}</td>
                <td className="px-3 py-3 text-xs tabular-nums">{reservation.timeSlot.startTime}</td>
                <td className="px-3 py-3 text-xs tabular-nums">{formatMoney(reservation.finalAmount, lang)}</td>
                <td className="px-5 py-3">
                  <div className="flex flex-wrap gap-1">
                    <ReservationStatusBadge status={reservation.status} />
                    <PaymentStatusBadge status={reservation.payment?.paymentStatus} />
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
