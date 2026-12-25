import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { ArrowLeft, ShieldCheck } from 'lucide-react';
import { apiErrorMessage } from '../../lib/api';
import { useAuth } from '../../context/AuthContext';
import { useI18n } from '../../lib/i18n';
import { Button, Field, Input } from '../../components/ui';
import { Logo } from '../../components/Logo';

export default function AdminLogin() {
  const { t, lang } = useI18n();
  const { login } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [form, setForm] = useState({ email: '', password: '' });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setLoading(true);
    setError('');
    try {
      await login(form.email, form.password, true);
      navigate(searchParams.get('next') || '/admin');
    } catch (requestError) {
      setError(apiErrorMessage(requestError, lang));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-ink px-4 py-12">
      <div className="w-full max-w-md">
        <div className="mb-8 flex justify-center text-cream">
          <Logo />
        </div>

        <div className="rounded-2xl bg-white p-8 shadow-card">
          <span className="inline-flex rounded-xl bg-cream-100 p-2.5 text-gold-dark">
            <ShieldCheck size={20} />
          </span>
          <h1 className="mt-4 text-xl font-semibold">{t('auth.admin.title')}</h1>
          <p className="mt-1 text-sm text-ink-600">{t('auth.admin.subtitle')}</p>

          <form onSubmit={submit} className="mt-6 space-y-4">
            <Field label={t('auth.email')}>
              <Input
                type="email"
                required
                dir="ltr"
                autoComplete="email"
                value={form.email}
                onChange={(event) => setForm({ ...form, email: event.target.value })}
                placeholder="admin@restaurant.test"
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

            <Button type="submit" className="w-full" loading={loading}>
              {t('auth.admin.button')}
            </Button>
          </form>
        </div>

        <Link to="/" className="mt-6 flex items-center justify-center gap-1.5 text-sm text-cream/70 hover:text-cream">
          <ArrowLeft size={14} className="rtl:rotate-180" />
          {t('auth.backToSite')}
        </Link>
      </div>
    </div>
  );
}
