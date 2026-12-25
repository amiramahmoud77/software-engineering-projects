import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { AlertTriangle, CheckCircle2, Info, ShieldCheck, Timer, XCircle } from 'lucide-react';
import { api, apiErrorCode, apiErrorMessage } from '../lib/api';
import { useI18n } from '../lib/i18n';
import { useToast } from '../context/ToastContext';
import { formatDate, formatMoney, secondsUntil } from '../lib/format';
import type { BookingDraft, Reservation } from '../lib/types';
import { Button, PageHeader, Spinner } from '../components/ui';

type Outcome = 'SUCCESS' | 'FAILURE';

export default function Payment() {
  const { draftId } = useParams();
  const { t, lang } = useI18n();
  const toast = useToast();
  const navigate = useNavigate();

  const [draft, setDraft] = useState<BookingDraft | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [expired, setExpired] = useState(false);
  const [released, setReleased] = useState(false);
  const [remaining, setRemaining] = useState(0);

  const [outcome, setOutcome] = useState<Outcome>('SUCCESS');
  const [payError, setPayError] = useState('');
  const [paying, setPaying] = useState(false);

  useEffect(() => {
    let active = true;
    api
      .get(`/bookings/hold/${draftId}`)
      .then((response) => {
        if (!active) return;
        const nextDraft = response.data.draft as BookingDraft;
        setDraft(nextDraft);
        setRemaining(secondsUntil(nextDraft.expiresAt));
      })
      .catch((error) => {
        if (!active) return;
        setLoadError(apiErrorMessage(error, lang));
        if (apiErrorCode(error) === 'HOLD_EXPIRED') setExpired(true);
      })
      .finally(() => active && setLoading(false));

    return () => {
      active = false;
    };
  }, [draftId, lang]);

  useEffect(() => {
    if (!draft || released || expired) return;
    const timer = window.setInterval(() => {
      const left = secondsUntil(draft.expiresAt);
      setRemaining(left);
      if (left === 0) setExpired(true);
    }, 1000);
    return () => window.clearInterval(timer);
  }, [draft, released, expired]);

  const minutes = Math.floor(remaining / 60);
  const seconds = remaining % 60;
  const timeLabel = `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;

  const summary = useMemo(() => {
    if (!draft) return null;
    return {
      total: draft.table.deposit,
      discount: draft.discountAmount,
      final: draft.finalAmount,
    };
  }, [draft]);

  const pay = async () => {
    if (!draft) return;
    setPaying(true);
    setPayError('');
    try {
      const response = await api.post('/payments', { draftId: draft.id, outcome });
      const reservation = response.data.reservation as Reservation;
      toast.success(t('payment.success'));
      navigate(`/reservations/${reservation.id}`, { replace: true });
    } catch (error) {
      const code = apiErrorCode(error);
      setPayError(apiErrorMessage(error, lang));
      if (code === 'HOLD_EXPIRED') setExpired(true);
      if (code === 'PAYMENT_FAILED') {
        setReleased(true);
        toast.error(t('payment.failed'));
      }
    } finally {
      setPaying(false);
    }
  };

  if (loading) return <Spinner label={t('common.loading')} />;

  if (!draft) {
    return (
      <div className="container-page py-20">
        <div className="mx-auto max-w-md rounded-2xl border border-red-200 bg-red-50 p-8 text-center">
          <AlertTriangle className="mx-auto text-red-600" size={26} />
          <h1 className="mt-4 text-lg font-semibold text-red-800">{t('payment.expired')}</h1>
          <p className="mt-2 text-sm text-red-700">{loadError || t('payment.expiredText')}</p>
          <Link to="/booking" className="btn-primary mt-6">
            {t('payment.backToBooking')}
          </Link>
        </div>
      </div>
    );
  }

  const options: { key: Outcome; title: string; text: string; icon: typeof CheckCircle2; tone: string }[] = [
    {
      key: 'SUCCESS',
      title: t('payment.outcomeSuccess'),
      text: t('payment.outcomeSuccessText'),
      icon: CheckCircle2,
      tone: 'border-emerald-300 bg-emerald-50 text-emerald-900',
    },
    {
      key: 'FAILURE',
      title: t('payment.outcomeFailure'),
      text: t('payment.outcomeFailureText'),
      icon: XCircle,
      tone: 'border-red-300 bg-red-50 text-red-900',
    },
  ];

  return (
    <div className="container-page py-12">
      <PageHeader eyebrow={t('nav.book')} title={t('payment.title')} subtitle={t('payment.subtitle')} />

      {expired ? (
        <div className="mb-6 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-amber-200 bg-amber-50 px-5 py-4 text-sm text-amber-900">
          <span className="flex items-center gap-2">
            <AlertTriangle size={17} />
            {t('payment.expiredText')}
          </span>
          <Link to="/booking" className="btn-outline btn-sm">
            {t('payment.backToBooking')}
          </Link>
        </div>
      ) : !released ? (
        <div className="mb-6 flex items-center gap-2 rounded-xl border border-cream-300 bg-white px-5 py-3 text-sm">
          <Timer size={17} className="text-gold-dark" />
          {t('payment.holdExpires')}
          <span className="font-bold tabular-nums text-ink">{timeLabel}</span>
        </div>
      ) : null}

      <div className="grid gap-6 lg:grid-cols-[1fr_360px]">
        {released ? (
          <div className="card p-6">
            <div className="flex items-start gap-3">
              <AlertTriangle className="mt-0.5 shrink-0 text-amber-600" size={20} />
              <div>
                <p className="text-base font-semibold">{t('payment.released')}</p>
                <p className="mt-1 text-sm leading-6 text-ink-600">{t('payment.releasedText')}</p>
              </div>
            </div>
            <div className="mt-6 flex flex-wrap gap-2">
              <Link to="/booking" className="btn-primary">
                {t('payment.bookAgain')}
              </Link>
              <Link to="/tables" className="btn-outline">
                {t('payment.browseTables')}
              </Link>
            </div>
          </div>
        ) : (
        <div className="card p-6">
          <div className="flex items-start gap-3 rounded-xl border border-cream-300 bg-cream-100/60 p-4">
            <ShieldCheck size={18} className="mt-0.5 shrink-0 text-gold-dark" />
            <div>
              <p className="text-sm font-semibold">{t('payment.simulationTitle')}</p>
              <p className="mt-1 text-xs leading-6 text-ink-600">{t('payment.simulationText')}</p>
            </div>
          </div>

          <fieldset className="mt-6">
            <legend className="mb-3 text-xs font-semibold text-ink-600">{t('payment.title')}</legend>
            <div className="grid gap-3 sm:grid-cols-2">
              {options.map((option) => {
                const active = outcome === option.key;
                const Icon = option.icon;
                return (
                  <button
                    key={option.key}
                    type="button"
                    onClick={() => setOutcome(option.key)}
                    aria-pressed={active}
                    className={`flex flex-col items-start gap-2 rounded-xl border p-4 text-start transition ${
                      active ? `${option.tone} ring-2 ring-gold/40` : 'border-cream-300 bg-white hover:border-gold/50'
                    }`}
                  >
                    <span className="flex items-center gap-2 text-sm font-semibold">
                      <Icon size={17} />
                      {option.title}
                    </span>
                    <span className="text-[11px] leading-5 opacity-80">{option.text}</span>
                  </button>
                );
              })}
            </div>
          </fieldset>

          {payError ? <p className="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{payError}</p> : null}

          <Button className="mt-6 w-full" onClick={pay} loading={paying} disabled={expired}>
            {paying ? t('payment.processing') : `${t('payment.run')} · ${summary ? formatMoney(summary.final, lang) : ''}`}
          </Button>

          <p className="mt-4 flex items-start gap-2 text-[11px] leading-5 text-ink-600/80">
            <Info size={13} className="mt-0.5 shrink-0" />
            {t('booking.summary.depositNote')}
          </p>
        </div>
        )}

        <aside className="lg:sticky lg:top-24 lg:h-fit">
          <div className="card overflow-hidden">
            <img src={draft.table.image || '/images/table-1.jpg'} alt="" className="h-36 w-full object-cover" />
            <div className="p-6">
              <h2 className="text-lg font-semibold">{t('booking.summary.title')}</h2>
              <dl className="mt-4 space-y-2.5 text-sm">
                <div className="flex items-center justify-between gap-3">
                  <dt className="text-ink-600">{t('common.table')}</dt>
                  <dd className="font-semibold">
                    {draft.table.tableNumber} ·{' '}
                    {lang === 'en' ? draft.table.zone.nameEn || draft.table.zone.name : draft.table.zone.name}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <dt className="text-ink-600">{t('common.date')}</dt>
                  <dd className="font-semibold">{formatDate(draft.date, lang)}</dd>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <dt className="text-ink-600">{t('common.time')}</dt>
                  <dd className="font-semibold">
                    {draft.timeSlot.startTime} - {draft.timeSlot.endTime}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <dt className="text-ink-600">{t('booking.details.guests')}</dt>
                  <dd className="font-semibold">
                    {draft.guests} {t('common.guest')}
                  </dd>
                </div>
              </dl>

              {summary ? (
                <dl className="mt-4 space-y-2 border-t border-cream-200 pt-4 text-sm">
                  <div className="flex items-center justify-between">
                    <dt className="text-ink-600">{t('booking.summary.total')}</dt>
                    <dd className="tabular-nums">{formatMoney(summary.total, lang)}</dd>
                  </div>
                  <div className="flex items-center justify-between">
                    <dt className="text-ink-600">
                      {t('booking.summary.discount')}
                      {draft.voucherCode ? ` (${draft.voucherCode})` : ''}
                    </dt>
                    <dd className="tabular-nums text-emerald-700">
                      {summary.discount ? `- ${formatMoney(summary.discount, lang)}` : formatMoney(0, lang)}
                    </dd>
                  </div>
                  <div className="flex items-center justify-between border-t border-cream-200 pt-3 text-base font-bold">
                    <dt>{t('booking.summary.final')}</dt>
                    <dd className="tabular-nums">{formatMoney(summary.final, lang)}</dd>
                  </div>
                </dl>
              ) : null}
            </div>
          </div>
        </aside>
      </div>
    </div>
  );
}
