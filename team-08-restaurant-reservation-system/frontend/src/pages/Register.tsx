import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { UserPlus } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { apiErrorMessage } from '../lib/api';
import { useI18n } from '../lib/i18n';
import { Button, Field, Input } from '../components/ui';

export default function Register() {
  const { t, lang } = useI18n();
  const { register } = useAuth();
  const toast = useToast();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [form, setForm] = useState({ name: '', email: '', phone: '', password: '' });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const next = searchParams.get('next') || '/reservations';

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setLoading(true);
    setError('');
    try {
      await register(form);
      toast.success(t('auth.registerButton'));
      navigate(next);
    } catch (requestError) {
      setError(apiErrorMessage(requestError, lang));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="container-page py-14">
      <div className="mx-auto grid max-w-4xl overflow-hidden rounded-3xl border border-cream-200 bg-white shadow-card md:grid-cols-2">
        <div className="relative hidden md:block">
          <img src="/images/zone-outdoor.jpg" alt="" className="h-full w-full object-cover" />
          <div className="absolute inset-0 bg-gradient-to-t from-ink/90 to-ink/20" />
          <div className="absolute bottom-6 start-6 end-6 text-cream">
            <p className="text-lg font-semibold">{t('app.name')}</p>
            <p className="mt-1 text-sm text-cream/70">{t('app.tagline')}</p>
          </div>
        </div>

        <div className="p-8 sm:p-10">
          <h1 className="text-2xl font-semibold">{t('auth.register.title')}</h1>
          <p className="mt-2 text-sm text-ink-600">{t('auth.register.subtitle')}</p>

          <form onSubmit={submit} className="mt-7 space-y-4">
            <Field label={t('auth.name')}>
              <Input required minLength={2} value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} />
            </Field>
            <Field label={t('auth.email')}>
              <Input
                type="email"
                required
                dir="ltr"
                autoComplete="email"
                value={form.email}
                onChange={(event) => setForm({ ...form, email: event.target.value })}
                placeholder="name@example.com"
              />
            </Field>
            <Field label={t('auth.phone')}>
              <Input
                required
                dir="ltr"
                inputMode="tel"
                autoComplete="tel"
                value={form.phone}
                onChange={(event) => setForm({ ...form, phone: event.target.value })}
                placeholder="01000000000"
              />
            </Field>
            <Field label={t('auth.password')} hint={lang === 'en' ? 'At least 8 characters' : '٨ أحرف على الأقل'}>
              <Input
                type="password"
                required
                minLength={8}
                autoComplete="new-password"
                value={form.password}
                onChange={(event) => setForm({ ...form, password: event.target.value })}
              />
            </Field>

            {error ? <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p> : null}

            <Button type="submit" loading={loading} icon={UserPlus} className="w-full">
              {t('auth.registerButton')}
            </Button>
          </form>

          <p className="mt-6 text-sm text-ink-600">
            {t('auth.haveAccount')}{' '}
            <Link to="/login" className="font-semibold text-gold-dark hover:text-gold">
              {t('nav.login')}
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
