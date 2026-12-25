import { Link } from 'react-router-dom';
import { ArrowLeft, ArrowRight, LayoutGrid } from 'lucide-react';
import type { Zone } from '../lib/types';
import { useI18n } from '../lib/i18n';

export function ZoneCard({ zone }: { zone: Zone }) {
  const { lang, t, dir } = useI18n();
  const name = lang === 'en' ? zone.nameEn || zone.name : zone.name;
  const description = lang === 'en' ? zone.descriptionEn || zone.description : zone.description;
  const Arrow = dir === 'rtl' ? ArrowLeft : ArrowRight;

  return (
    <article className="group relative overflow-hidden rounded-2xl">
      <img src={zone.image || '/images/zone-indoor.jpg'} alt={name} className="h-64 w-full object-cover transition duration-700 group-hover:scale-105" loading="lazy" />
      <div className="absolute inset-0 bg-gradient-to-t from-ink/95 via-ink/45 to-transparent" />
      <div className="absolute inset-x-0 bottom-0 p-5 text-cream">
        <div className="flex items-center gap-2 text-[11px] font-semibold uppercase tracking-widest text-gold-light">
          <LayoutGrid size={13} />
          {zone.tablesCount ?? 0} {t('admin.zones.tables')}
        </div>
        <h3 className="mt-1.5 text-xl font-semibold">{name}</h3>
        <p className="mt-1.5 line-clamp-2 text-sm leading-6 text-cream/70">{description}</p>
        <Link to={`/tables?zoneId=${zone.id}`} className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-gold-light transition hover:text-gold">
          {t('home.zones.viewAll')}
          <Arrow size={13} />
        </Link>
      </div>
    </article>
  );
}
