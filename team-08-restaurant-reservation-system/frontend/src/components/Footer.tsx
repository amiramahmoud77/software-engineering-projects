import { Link } from 'react-router-dom';
import { Clock, Mail, MapPin, Phone } from 'lucide-react';
import { useSite } from '../context/SiteContext';
import { useI18n } from '../lib/i18n';
import { Logo } from './Logo';

export function Footer() {
  const { t, lang } = useI18n();
  const { settings } = useSite();
  const address = lang === 'en' ? settings.addressEn || settings.address : settings.address;
  const hours = lang === 'en' ? settings.workingHoursEn || settings.workingHours : settings.workingHours;

  return (
    <footer className="mt-20 bg-ink text-cream/80">
      <div className="container-page grid gap-10 py-14 sm:grid-cols-2 lg:grid-cols-4">
        <div>
          <div className="text-cream">
            <Logo />
          </div>
          <p className="mt-4 max-w-xs text-sm leading-6 text-cream/60">{t('footer.about')}</p>
        </div>

        <div>
          <h3 className="mb-4 text-sm font-semibold text-cream">{t('footer.links')}</h3>
          <ul className="space-y-2 text-sm">
            <li>
              <Link to="/" className="transition hover:text-gold-light">
                {t('nav.home')}
              </Link>
            </li>
            <li>
              <Link to="/tables" className="transition hover:text-gold-light">
                {t('nav.tables')}
              </Link>
            </li>
            <li>
              <Link to="/booking" className="transition hover:text-gold-light">
                {t('nav.book')}
              </Link>
            </li>
            <li>
              <Link to="/reservations" className="transition hover:text-gold-light">
                {t('nav.reservations')}
              </Link>
            </li>
            <li>
              <Link to="/admin/login" className="transition hover:text-gold-light">
                {t('footer.admin')}
              </Link>
            </li>
          </ul>
        </div>

        <div>
          <h3 className="mb-4 text-sm font-semibold text-cream">{t('footer.contact')}</h3>
          <ul className="space-y-3 text-sm">
            <li className="flex items-start gap-2">
              <MapPin size={16} className="mt-0.5 text-gold" />
              <span>{address}</span>
            </li>
            <li className="flex items-center gap-2">
              <Phone size={16} className="text-gold" />
              <span dir="ltr">{settings.phone}</span>
            </li>
            <li className="flex items-center gap-2">
              <Mail size={16} className="text-gold" />
              <span dir="ltr">{settings.email}</span>
            </li>
          </ul>
        </div>

        <div>
          <h3 className="mb-4 text-sm font-semibold text-cream">{t('footer.hours')}</h3>
          <p className="flex items-start gap-2 text-sm">
            <Clock size={16} className="mt-0.5 text-gold" />
            <span>{hours}</span>
          </p>
          <p className="mt-6 text-xs leading-6 text-cream/50">
            © {new Date().getFullYear()} {lang === 'en' ? settings.restaurantNameEn || settings.restaurantName : settings.restaurantName}. {t('footer.rights')}.
          </p>
        </div>
      </div>
    </footer>
  );
}
