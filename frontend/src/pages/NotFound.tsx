import { Link } from 'react-router-dom';
import { Compass } from 'lucide-react';
import { useI18n } from '../lib/i18n';

export default function NotFound() {
  const { t } = useI18n();
  return (
    <div className="container-page flex min-h-[60vh] flex-col items-center justify-center py-20 text-center">
      <span className="rounded-full bg-cream-100 p-4 text-gold-dark">
        <Compass size={28} />
      </span>
      <h1 className="mt-5 text-2xl font-semibold">{t('notFound.title')}</h1>
      <p className="mt-2 text-sm text-ink-600">{t('notFound.text')}</p>
      <Link to="/" className="btn-primary mt-6">
        {t('notFound.action')}
      </Link>
    </div>
  );
}
