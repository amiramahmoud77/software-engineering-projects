import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, ArrowRight, CalendarCheck, Clock3, CreditCard, LayoutGrid, ShieldCheck, Sparkles, Star, UtensilsCrossed } from 'lucide-react';
import { api } from '../lib/api';
import { useI18n } from '../lib/i18n';
import { useSite } from '../context/SiteContext';
import type { RestaurantTable, Zone } from '../lib/types';
import { ZoneCard } from '../components/ZoneCard';
import { TableCard } from '../components/TableCard';
import { Spinner } from '../components/ui';

type Stats = { zones: number; tables: number; reservations: number; guests: number };

export default function Home() {
  const { t, lang, dir } = useI18n();
  const { settings, testimonials } = useSite();
  const [zones, setZones] = useState<Zone[]>([]);
  const [tables, setTables] = useState<RestaurantTable[]>([]);
  const [stats, setStats] = useState<Stats | null>(null);
  const [loading, setLoading] = useState(true);
  const Arrow = dir === 'rtl' ? ArrowLeft : ArrowRight;

  useEffect(() => {
    let active = true;
    Promise.all([api.get('/zones'), api.get('/tables'), api.get('/stats')])
      .then(([zonesResponse, tablesResponse, statsResponse]) => {
        if (!active) return;
        setZones(zonesResponse.data.zones as Zone[]);
        setTables(tablesResponse.data.tables as RestaurantTable[]);
        setStats(statsResponse.data as Stats);
      })
      .catch(() => undefined)
      .finally(() => active && setLoading(false));
    return () => {
      active = false;
    };
  }, []);

  const featured = tables.filter((table) => table.status === 'AVAILABLE').slice(0, 3);
  const restaurantName = lang === 'en' ? settings.restaurantNameEn || settings.restaurantName : settings.restaurantName;
  const tagline = lang === 'en' ? settings.taglineEn || settings.tagline : settings.tagline;

  const features = [
    { icon: CalendarCheck, title: t('home.features.instant.title'), text: t('home.features.instant.text') },
    { icon: Clock3, title: t('home.features.hold.title'), text: t('home.features.hold.text') },
    { icon: CreditCard, title: t('home.features.deposit.title'), text: t('home.features.deposit.text') },
    { icon: ShieldCheck, title: t('home.features.cancel.title'), text: t('home.features.cancel.text') },
  ];

  const steps = [
    { title: t('home.how.step1.title'), text: t('home.how.step1.text') },
    { title: t('home.how.step2.title'), text: t('home.how.step2.text') },
    { title: t('home.how.step3.title'), text: t('home.how.step3.text') },
  ];

  return (
    <div>
      <section className="relative min-h-[560px] overflow-hidden bg-ink">
        <img src="/images/hero.jpg" alt={restaurantName} className="absolute inset-0 h-full w-full object-cover" />
        <div className="hero-overlay absolute inset-0" />
        <div className="container-page relative flex min-h-[560px] flex-col justify-center py-20 text-cream">
          <span className="inline-flex w-fit items-center gap-2 rounded-full border border-gold/40 bg-ink/40 px-3 py-1.5 text-[11px] font-semibold text-gold-light backdrop-blur">
            <Sparkles size={13} />
            {t('home.eyebrow')}
          </span>
          <h1 className="mt-5 max-w-2xl text-4xl leading-tight sm:text-5xl lg:text-6xl">{t('home.title')}</h1>
          <p className="mt-4 max-w-xl text-base leading-8 text-cream/75">{t('home.subtitle')}</p>
          <p className="mt-2 text-sm text-gold-light">{tagline}</p>

          <div className="mt-8 flex flex-wrap gap-3">
            <Link to="/booking" className="btn-gold">
              <CalendarCheck size={17} />
              {t('home.bookNow')}
            </Link>
            <Link to="/tables" className="btn border border-white/25 text-cream hover:border-gold/70 hover:bg-white/5">
              {t('home.browseTables')}
              <Arrow size={16} />
            </Link>
          </div>

          <dl className="mt-12 grid max-w-2xl grid-cols-2 gap-6 border-t border-white/15 pt-6 sm:grid-cols-4">
            {[
              { label: t('home.stats.zones'), value: stats?.zones ?? zones.length },
              { label: t('home.stats.tables'), value: stats?.tables ?? tables.length },
              { label: t('home.stats.reservations'), value: stats?.reservations ?? 0 },
              { label: t('home.stats.guests'), value: stats?.guests ?? 0 },
            ].map((item) => (
              <div key={item.label}>
                <dt className="text-[11px] uppercase tracking-widest text-cream/50">{item.label}</dt>
                <dd className="mt-1 text-2xl font-semibold tabular-nums">{item.value}</dd>
              </div>
            ))}
          </dl>
        </div>
      </section>

      <section className="container-page -mt-10 relative z-10">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {features.map((feature) => (
            <div key={feature.title} className="card p-5">
              <span className="inline-flex rounded-xl bg-cream-100 p-2.5 text-gold-dark">
                <feature.icon size={18} />
              </span>
              <h3 className="mt-3 text-base font-semibold">{feature.title}</h3>
              <p className="mt-1.5 text-sm leading-6 text-ink-600">{feature.text}</p>
            </div>
          ))}
        </div>
      </section>

      <section className="container-page mt-20">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <span className="section-eyebrow">{t('home.zones.title')}</span>
            <h2 className="section-title">{t('home.zones.subtitle')}</h2>
          </div>
          <Link to="/tables" className="inline-flex items-center gap-1.5 text-sm font-semibold text-gold-dark hover:text-gold">
            {t('home.zones.viewAll')}
            <Arrow size={15} />
          </Link>
        </div>

        {loading ? (
          <Spinner label={t('common.loading')} />
        ) : (
          <div className="mt-8 grid gap-5 sm:grid-cols-2">
            {zones.map((zone) => (
              <ZoneCard key={zone.id} zone={zone} />
            ))}
          </div>
        )}
      </section>

      <section className="container-page mt-20">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <span className="section-eyebrow">{t('home.tables.title')}</span>
            <h2 className="section-title">{t('home.tables.subtitle')}</h2>
          </div>
        </div>
        {loading ? (
          <Spinner label={t('common.loading')} />
        ) : (
          <div className="mt-8 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {featured.map((table) => (
              <TableCard key={table.id} table={table} />
            ))}
          </div>
        )}
      </section>

      <section className="mt-20 bg-ink py-16 text-cream">
        <div className="container-page">
          <span className="section-eyebrow text-gold-light">{t('home.how.title')}</span>
          <h2 className="max-w-lg text-2xl font-semibold sm:text-3xl">{t('home.how.subtitle')}</h2>
          <div className="mt-10 grid gap-8 sm:grid-cols-3">
            {steps.map((step, index) => (
              <div key={step.title} className="relative border-t border-white/15 pt-6">
                <span className="absolute -top-4 flex h-8 w-8 items-center justify-center rounded-full bg-gold text-sm font-bold text-ink">
                  {index + 1}
                </span>
                <h3 className="mt-2 text-base font-semibold">{step.title}</h3>
                <p className="mt-2 text-sm leading-7 text-cream/65">{step.text}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {testimonials.length > 0 ? (
        <section className="container-page mt-20">
          <span className="section-eyebrow">{t('home.reviews.title')}</span>
          <h2 className="section-title">{t('home.reviews.subtitle')}</h2>
          <div className="mt-8 grid gap-5 md:grid-cols-3">
            {testimonials.slice(0, 3).map((review) => (
              <figure key={review.id} className="card flex h-full flex-col p-6">
                <div className="flex gap-1 text-gold">
                  {Array.from({ length: review.rating }).map((_, index) => (
                    <Star key={index} size={14} fill="currentColor" />
                  ))}
                </div>
                <blockquote className="mt-4 flex-1 text-sm leading-7 text-ink-700">
                  {lang === 'en' ? review.messageEn || review.message : review.message}
                </blockquote>
                <figcaption className="mt-5 border-t border-cream-200 pt-4">
                  <p className="text-sm font-semibold">{review.name}</p>
                  <p className="text-[11px] text-ink-600/70">{review.context}</p>
                </figcaption>
              </figure>
            ))}
          </div>
        </section>
      ) : null}

      <section className="container-page mt-20">
        <div className="relative overflow-hidden rounded-3xl bg-ink px-6 py-14 text-center text-cream sm:px-12">
          <img src="/images/zone-family.jpg" alt="" className="absolute inset-0 h-full w-full object-cover opacity-25" />
          <div className="relative">
            <UtensilsCrossed className="mx-auto text-gold" size={26} />
            <h2 className="mt-4 text-2xl font-semibold sm:text-3xl">{t('home.cta.title')}</h2>
            <p className="mx-auto mt-3 max-w-md text-sm leading-7 text-cream/70">{t('home.cta.text')}</p>
            <Link to="/booking" className="btn-gold mt-7">
              <CalendarCheck size={17} />
              {t('home.bookNow')}
            </Link>
          </div>
        </div>
      </section>

      <section className="container-page mt-16">
        <div className="flex flex-col gap-4 rounded-2xl border border-cream-300 bg-white/70 p-6 sm:flex-row sm:items-center">
          <span className="inline-flex rounded-xl bg-cream-100 p-3 text-gold-dark">
            <LayoutGrid size={20} />
          </span>
          <div>
            <h3 className="text-sm font-semibold">{t('home.policy.title')}</h3>
            <p className="mt-1 text-sm leading-7 text-ink-600">{settings.bookingPolicy}</p>
          </div>
        </div>
      </section>
    </div>
  );
}
