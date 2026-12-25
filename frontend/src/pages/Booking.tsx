import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { BadgeCheck, CalendarDays, Clock3, CreditCard, Tag, Users } from 'lucide-react';
import { api, apiErrorMessage } from '../lib/api';
import { useI18n } from '../lib/i18n';
import { useSite } from '../context/SiteContext';
import { useToast } from '../context/ToastContext';
import { addDaysIso, formatDate, formatMoney, todayIso } from '../lib/format';
import type { BookingDraft, RestaurantTable, TimeSlot, Zone } from '../lib/types';
import { TableCard } from '../components/TableCard';
import { Button, Field, Input, PageHeader, Select, Spinner } from '../components/ui';

type VoucherInfo = { code: string; discount: number; discountAmount: number };

export default function Booking() {
  const { t, lang } = useI18n();
  const { settings } = useSite();
  const toast = useToast();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();

  const [zones, setZones] = useState<Zone[]>([]);
  const [slots, setSlots] = useState<TimeSlot[]>([]);
  const [tables, setTables] = useState<RestaurantTable[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [date, setDate] = useState(searchParams.get('date') || todayIso());
  const [slotId, setSlotId] = useState(searchParams.get('slotId') || '');
  const [guests, setGuests] = useState(searchParams.get('guests') || '2');
  const [zoneId, setZoneId] = useState('');
  const [selected, setSelected] = useState<RestaurantTable | null>(null);

  const [voucherInput, setVoucherInput] = useState('');
  const [voucher, setVoucher] = useState<VoucherInfo | null>(null);
  const [voucherError, setVoucherError] = useState('');
  const [applyingVoucher, setApplyingVoucher] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    Promise.all([api.get('/zones'), api.get('/timeslots')])
      .then(([zonesResponse, slotsResponse]) => {
        setZones(zonesResponse.data.zones as Zone[]);
        setSlots(slotsResponse.data.slots as TimeSlot[]);
      })
      .catch(() => undefined);
  }, []);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    const params: Record<string, string> = { date };
    if (slotId) params.timeSlotId = slotId;
    if (guests) params.guests = guests;
    if (zoneId) params.zoneId = zoneId;

    api
      .get('/availability', { params })
      .then((response) => {
        if (!active) return;
        const list = response.data.tables as RestaurantTable[];
        setTables(list);
        const requested = Number(searchParams.get('tableId') || 0);
        if (requested) {
          const match = list.find((table) => table.id === requested && table.available);
          if (match) setSelected((current) => current || match);
        }
      })
      .catch((requestError) => {
        if (active) setError(apiErrorMessage(requestError, lang));
      })
      .finally(() => active && setLoading(false));

    return () => {
      active = false;
    };
  }, [date, slotId, guests, zoneId, lang, searchParams]);

  useEffect(() => {
    if (!selected) return;
    const capacity = selected.capacity;
    if (Number(guests) > capacity) setGuests(String(capacity));
  }, [selected, guests]);

  const slot = useMemo(() => slots.find((item) => String(item.id) === slotId), [slots, slotId]);
  const total = selected?.deposit ?? 0;
  const discountAmount = voucher?.discountAmount ?? 0;
  const finalAmount = Math.max(total - discountAmount, 0);

  const dateOptions = useMemo(() => {
    const options: string[] = [];
    const max = Math.min(settings.maxAdvanceDays || 60, 30);
    for (let index = 0; index < max; index += 1) options.push(addDaysIso(index));
    return options;
  }, [settings.maxAdvanceDays]);

  const applyVoucher = async () => {
    if (!voucherInput.trim() || !selected) return;
    setApplyingVoucher(true);
    setVoucherError('');
    try {
      const response = await api.post('/vouchers/validate', { code: voucherInput.trim(), amount: selected.deposit });
      const info = response.data.voucher as { code: string; discount: number; discountAmount: number };
      setVoucher(info);
      toast.success(`${t('booking.details.voucherApplied')} · ${info.discount}%`);
    } catch (requestError) {
      setVoucher(null);
      setVoucherError(apiErrorMessage(requestError, lang));
    } finally {
      setApplyingVoucher(false);
    }
  };

  const submit = async () => {
    if (!selected) {
      toast.error(t('booking.selectTableFirst'));
      return;
    }
    if (!slotId) {
      toast.error(t('common.time'));
      return;
    }
    setSubmitting(true);
    try {
      const response = await api.post('/bookings/hold', {
        tableId: selected.id,
        date,
        timeSlotId: Number(slotId),
        guests: Number(guests),
        voucherCode: voucher?.code,
      });
      const draft = response.data.draft as BookingDraft;
      navigate(`/payment/${draft.id}`);
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="container-page py-12">
      <PageHeader eyebrow={t('nav.book')} title={t('booking.title')} subtitle={t('booking.subtitle')} />

      <div className="grid gap-6 lg:grid-cols-[1fr_360px]">
        <div className="space-y-6">
          <div className="card p-5">
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
              <Field label={t('tables.filter.date')}>
                <Select
                  value={date}
                  onChange={(event) => {
                    setDate(event.target.value);
                    setSelected(null);
                  }}
                >
                  {dateOptions.map((option) => (
                    <option key={option} value={option}>
                      {formatDate(option, lang)}
                    </option>
                  ))}
                </Select>
              </Field>

              <Field label={t('tables.filter.slot')}>
                <Select
                  value={slotId}
                  onChange={(event) => {
                    setSlotId(event.target.value);
                    setSelected(null);
                  }}
                >
                  <option value="">{t('common.time')}</option>
                  {slots.map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.startTime} - {item.endTime}
                    </option>
                  ))}
                </Select>
              </Field>

              <Field label={t('booking.details.guests')}>
                <Select
                  value={guests}
                  onChange={(event) => {
                    setGuests(event.target.value);
                    setSelected(null);
                  }}
                >
                  {Array.from({ length: 10 }).map((_, index) => (
                    <option key={index + 1} value={index + 1}>
                      {index + 1}
                    </option>
                  ))}
                </Select>
              </Field>

              <Field label={t('tables.filter.zone')}>
                <Select
                  value={zoneId}
                  onChange={(event) => {
                    setZoneId(event.target.value);
                    setSelected(null);
                  }}
                >
                  <option value="">{t('tables.filter.allZones')}</option>
                  {zones.map((zone) => (
                    <option key={zone.id} value={zone.id}>
                      {lang === 'en' ? zone.nameEn || zone.name : zone.name}
                    </option>
                  ))}
                </Select>
              </Field>
            </div>
          </div>

          {selected ? (
            <div className="card p-5">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2 text-sm font-semibold">
                  <BadgeCheck className="text-emerald-600" size={18} />
                  {t('booking.selectTable')}: {t('common.table')} {selected.tableNumber}
                </div>
                <Button variant="ghost" size="sm" onClick={() => setSelected(null)}>
                  {t('booking.changeTable')}
                </Button>
              </div>
              <div className="mt-4 grid gap-3 sm:grid-cols-4">
                <div className="rounded-xl bg-cream-100 px-4 py-3">
                  <p className="text-[11px] text-ink-600">{t('common.zone')}</p>
                  <p className="mt-0.5 text-sm font-semibold">{lang === 'en' ? selected.zone.nameEn || selected.zone.name : selected.zone.name}</p>
                </div>
                <div className="rounded-xl bg-cream-100 px-4 py-3">
                  <p className="text-[11px] text-ink-600">{t('common.capacity')}</p>
                  <p className="mt-0.5 text-sm font-semibold">
                    {selected.capacity} {t('common.guest')}
                  </p>
                </div>
                <div className="rounded-xl bg-cream-100 px-4 py-3">
                  <p className="text-[11px] text-ink-600">{t('common.deposit')}</p>
                  <p className="mt-0.5 text-sm font-semibold tabular-nums">{formatMoney(selected.deposit, lang)}</p>
                </div>
                <div className="rounded-xl bg-cream-100 px-4 py-3">
                  <p className="text-[11px] text-ink-600">{t('common.time')}</p>
                  <p className="mt-0.5 text-sm font-semibold">{slot ? `${slot.startTime} - ${slot.endTime}` : '—'}</p>
                </div>
              </div>
            </div>
          ) : null}

          <div>
            <h2 className="mb-4 text-lg font-semibold">{selected ? t('booking.changeTable') : t('booking.selectTable')}</h2>
            {loading ? (
              <Spinner label={t('common.loading')} />
            ) : error ? (
              <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
            ) : (
              <div className="grid gap-5 sm:grid-cols-2">
                {tables
                  .filter((table) => table.available)
                  .map((table) => (
                    <div
                      key={table.id}
                      className={`transition ${selected?.id === table.id ? 'rounded-2xl ring-2 ring-gold ring-offset-2 ring-offset-cream' : ''}`}
                    >
                      <TableCard
                        table={table}
                        date={date}
                        slotId={slotId ? Number(slotId) : undefined}
                        guests={Number(guests)}
                        onSelect={() => setSelected(table)}
                      />
                    </div>
                  ))}
              </div>
            )}
          </div>
        </div>

        <aside className="lg:sticky lg:top-24 lg:h-fit">
          <div className="card p-6">
            <h2 className="text-lg font-semibold">{t('booking.summary.title')}</h2>

            <dl className="mt-4 space-y-3 text-sm">
              <div className="flex items-center justify-between gap-3">
                <dt className="flex items-center gap-2 text-ink-600">
                  <CalendarDays size={15} /> {t('common.date')}
                </dt>
                <dd className="font-semibold">{formatDate(date, lang)}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="flex items-center gap-2 text-ink-600">
                  <Clock3 size={15} /> {t('common.time')}
                </dt>
                <dd className="font-semibold">{slot ? `${slot.startTime} - ${slot.endTime}` : '—'}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="flex items-center gap-2 text-ink-600">
                  <Users size={15} /> {t('booking.details.guests')}
                </dt>
                <dd className="font-semibold">
                  {guests} {t('common.guest')}
                </dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="flex items-center gap-2 text-ink-600">
                  <CreditCard size={15} /> {t('common.table')}
                </dt>
                <dd className="font-semibold">{selected ? `${t('common.table')} ${selected.tableNumber}` : '—'}</dd>
              </div>
            </dl>

            <div className="mt-5 border-t border-cream-200 pt-4">
              <Field label={t('booking.details.voucher')}>
                <div className="flex gap-2">
                  <Input
                    value={voucherInput}
                    onChange={(event) => setVoucherInput(event.target.value.toUpperCase())}
                    placeholder={t('booking.details.voucherPlaceholder')}
                    dir="ltr"
                  />
                  <Button variant="outline" size="sm" onClick={applyVoucher} loading={applyingVoucher} icon={Tag}>
                    {t('booking.details.applyVoucher')}
                  </Button>
                </div>
              </Field>
              {voucher ? (
                <p className="mt-2 flex items-center justify-between rounded-lg bg-emerald-50 px-3 py-2 text-xs text-emerald-800">
                  <span>
                    {voucher.code} · {voucher.discount}%
                  </span>
                  <button
                    type="button"
                    className="font-semibold underline"
                    onClick={() => {
                      setVoucher(null);
                      setVoucherInput('');
                    }}
                  >
                    {t('booking.details.removeVoucher')}
                  </button>
                </p>
              ) : null}
              {voucherError ? <p className="mt-2 text-xs font-semibold text-red-600">{voucherError}</p> : null}
            </div>

            <dl className="mt-5 space-y-2 border-t border-cream-200 pt-4 text-sm">
              <div className="flex items-center justify-between">
                <dt className="text-ink-600">{t('booking.summary.total')}</dt>
                <dd className="tabular-nums">{formatMoney(total, lang)}</dd>
              </div>
              <div className="flex items-center justify-between">
                <dt className="text-ink-600">{t('booking.summary.discount')}</dt>
                <dd className="tabular-nums text-emerald-700">{discountAmount ? `- ${formatMoney(discountAmount, lang)}` : formatMoney(0, lang)}</dd>
              </div>
              <div className="flex items-center justify-between border-t border-cream-200 pt-3 text-base font-bold">
                <dt>{t('booking.summary.final')}</dt>
                <dd className="tabular-nums">{formatMoney(finalAmount, lang)}</dd>
              </div>
            </dl>

            <p className="mt-3 text-[11px] leading-5 text-ink-600/80">{t('booking.summary.depositNote')}</p>

            <Button className="mt-5 w-full" onClick={submit} loading={submitting} disabled={!selected || !slotId}>
              {t('booking.continue')}
            </Button>
            <p className="mt-3 text-center text-[11px] text-ink-600/70">{t('booking.holdNotice')}</p>
          </div>

          <div className="mt-4 rounded-2xl border border-cream-300 bg-white/70 p-5">
            <h3 className="text-sm font-semibold">{t('booking.policy')}</h3>
            <p className="mt-1.5 text-xs leading-6 text-ink-600">{settings.bookingPolicy}</p>
          </div>
        </aside>
      </div>
    </div>
  );
}
