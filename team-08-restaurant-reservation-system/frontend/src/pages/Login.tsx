import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { LogIn } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { apiErrorMessage } from '../lib/api';
import { useI18n } from '../lib/i18n';
import { Button, Field, Input } from '../components/ui';

export default function Login() {
  const { t, lang } = useI18n();
  const { login } = useAuth();
  const toast = useToast();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [form, setForm] = useState({ email: '', password: '' });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const next = searchParams.get('next') || '/reservations';

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setLoading(true);
    setError('');
    try {
      await login(form.email, form.password);
      toast.success(t('auth.loginButton'));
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
          <img src="/images/table-2.jpg" alt="" className="h-full w-full object-cover" />
          <div className="absolute inset-0 bg-gradient-to-t from-ink/90 to-ink/20" />
          <div className="absolute bottom-6 start-6 end-6 text-cream">
            <p className="text-lg font-semibold">{t('app.name')}</p>
            <p className="mt-1 text-sm text-cream/70">{t('app.tagline')}</p>
          </div>
        </div>

        <div className="p-8 sm:p-10">
          <h1 className="text-2xl font-semibold">{t('auth.login.title')}</h1>
          <p className="mt-2 text-sm text-ink-600">{t('auth.login.subtitle')}</p>

          <form onSubmit={submit} className="mt-7 space-y-4">
            <Field label={t('auth.email')}>
              <Input
                type="email"
                required
                autoComplete="email"
                value={form.email}
                onChange={(event) => setForm({ ...form, email: event.target.value })}
                placeholder="name@example.com"
                dir="ltr"
              />
            </Field>
            <Field label={t('auth.password')}>
              <Input
                type="password"
                required
                autoComplete="current-password"
                value={form.password}
                onChange={(event) => setForm({ ...form, password: event.target.value })}
              />
            </Field>

            {error ? <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p> : null}

            <Button type="submit" loading={loading} icon={LogIn} className="w-full">
              {t('auth.loginButton')}
            </Button>
          </form>

          <p className="mt-6 text-sm text-ink-600">
            {t('auth.noAccount')}{' '}
            <Link to="/register" className="font-semibold text-gold-dark hover:text-gold">
              {t('nav.register')}
            </Link>
          </p>
          <p className="mt-2 text-xs text-ink-600/70">
            <Link to="/admin/login" className="hover:text-gold-dark">
              {t('auth.adminLink')}
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
