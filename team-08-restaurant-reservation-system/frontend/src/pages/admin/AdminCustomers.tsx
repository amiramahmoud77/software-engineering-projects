import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Search } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { formatDateTime } from '../../lib/format';
import type { User } from '../../lib/types';
import { Field, Input, PageHeader, Spinner } from '../../components/ui';

type CustomerRow = User & { reservationsCount: number };

export default function AdminCustomers() {
  const { t, lang } = useI18n();
  const [customers, setCustomers] = useState<CustomerRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const response = await api.get('/admin/customers', { params: { q: search || undefined } });
      setCustomers(response.data.customers as CustomerRow[]);
      setError('');
    } catch (requestError) {
      setError(apiErrorMessage(requestError, lang));
    } finally {
      setLoading(false);
    }
  }, [search, lang]);

  useEffect(() => {
    const timer = window.setTimeout(load, 250);
    return () => window.clearTimeout(timer);
  }, [load]);

  return (
    <div>
      <PageHeader eyebrow={t('nav.admin')} title={t('admin.customers.title')} subtitle={t('admin.customers.subtitle')} />

      <div className="card p-5">
        <Field label={t('common.search')}>
          <div className="relative max-w-md">
            <Search size={15} className="absolute start-3 top-1/2 -translate-y-1/2 text-ink-600/50" />
            <Input className="ps-9" value={search} onChange={(event) => setSearch(event.target.value)} placeholder={t('admin.customers.search')} />
          </div>
        </Field>
      </div>

      {loading ? (
        <Spinner label={t('common.loading')} />
      ) : error ? (
        <div className="mt-5 rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
      ) : customers.length === 0 ? (
        <p className="mt-8 rounded-xl border border-dashed border-cream-300 px-6 py-10 text-center text-sm text-ink-600">{t('admin.customers.empty')}</p>
      ) : (
        <div className="mt-5 card overflow-x-auto">
          <table className="w-full min-w-[720px] text-sm">
            <thead>
              <tr className="border-b border-cream-200 bg-cream-100/60 text-[11px] uppercase tracking-wider text-ink-600">
                <th className="px-5 py-3 text-start font-semibold">{t('profile.name')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('profile.email')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('profile.phone')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('admin.customers.joined')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('admin.customers.count')}</th>
                <th className="px-5 py-3 text-end font-semibold">{t('common.actions')}</th>
              </tr>
            </thead>
            <tbody>
              {customers.map((customer) => (
                <tr key={customer.id} className="border-b border-cream-200/70 last:border-0 hover:bg-cream-100/40">
                  <td className="px-5 py-3 font-semibold">{customer.name}</td>
                  <td className="px-3 py-3 text-xs text-ink-600" dir="ltr">
                    {customer.email}
                  </td>
                  <td className="px-3 py-3 text-xs text-ink-600" dir="ltr">
                    {customer.phone}
                  </td>
                  <td className="px-3 py-3 text-xs text-ink-600">{customer.createdAt ? formatDateTime(customer.createdAt, lang) : '—'}</td>
                  <td className="px-3 py-3 text-xs tabular-nums">{customer.reservationsCount}</td>
                  <td className="px-5 py-3 text-end">
                    <Link to={`/admin/customers/${customer.id}`} className="btn-outline btn-sm">
                      {t('common.details')}
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
