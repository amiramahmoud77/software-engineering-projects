import { useSite } from '../context/SiteContext';
import { useI18n } from '../lib/i18n';

export function Logo({ compact = false }: { compact?: boolean }) {
  const { lang } = useI18n();
  const { settings } = useSite();
  const name = lang === 'en' ? settings.restaurantNameEn || settings.restaurantName : settings.restaurantName;

  return (
    <span className="flex items-center gap-2.5">
      <span className="flex h-10 w-10 items-center justify-center rounded-full border border-gold/50 bg-ink-900">
        <svg viewBox="0 0 32 32" className="h-6 w-6" aria-hidden="true">
          <path d="M16 4c2.6 2.2 4 5 4 8 0 1.4-.3 2.7-.9 3.9" fill="none" stroke="#dcc188" strokeWidth="1.6" strokeLinecap="round" />
          <path d="M16 4c-2.6 2.2-4 5-4 8 0 1.4.3 2.7.9 3.9" fill="none" stroke="#bf9a4f" strokeWidth="1.6" strokeLinecap="round" />
          <path d="M9 27h14M11 27V17.5h10V27M14.5 21h3" fill="none" stroke="#faf7f2" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      </span>
      {compact ? null : (
        <span className="flex flex-col leading-tight">
          <span className="text-base font-semibold tracking-tight">{name}</span>
          <span className="text-[10px] uppercase tracking-[0.18em] text-gold">{lang === 'en' ? 'Reservations' : 'حجز الترابيزات'}</span>
        </span>
      )}
    </span>
  );
}
