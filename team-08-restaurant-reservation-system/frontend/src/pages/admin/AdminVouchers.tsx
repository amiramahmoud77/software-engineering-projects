import { useCallback, useEffect, useState } from 'react';
import { Pencil, Plus, Trash2 } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { useToast } from '../../context/ToastContext';
import { formatDateTime } from '../../lib/format';
import type { Voucher } from '../../lib/types';
import { Badge, Button, Field, Input, Modal, PageHeader, Spinner } from '../../components/ui';

type FormState = { code: string; discount: string; expiryDate: string; isActive: boolean };

const emptyForm: FormState = { code: '', discount: '10', expiryDate: '', isActive: true };

const toInputDate = (value: string) => value.slice(0, 10);

export default function AdminVouchers() {
  const { t, lang } = useI18n();
  const toast = useToast();
  const [vouchers, setVouchers] = useState<Voucher[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<Voucher | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<Voucher | null>(null);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const response = await api.get('/admin/vouchers');
      setVouchers(response.data.vouchers as Voucher[]);
      setError('');
    } catch (requestError) {
      setError(apiErrorMessage(requestError, lang));
    } finally {
      setLoading(false);
    }
  }, [lang]);

  useEffect(() => {
    load();
  }, [load]);

  const openCreate = () => {
    setEditing(null);
    const inThirtyDays = new Date();
    inThirtyDays.setDate(inThirtyDays.getDate() + 30);
    setForm({ ...emptyForm, expiryDate: inThirtyDays.toISOString().slice(0, 10) });
    setFormError('');
    setModalOpen(true);
  };

  const openEdit = (voucher: Voucher) => {
    setEditing(voucher);
    setForm({
      code: voucher.code,
      discount: String(voucher.discount),
      expiryDate: toInputDate(voucher.expiryDate),
      isActive: voucher.isActive,
    });
    setFormError('');
    setModalOpen(true);
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    setSaving(true);
    setFormError('');
    const payload = {
      code: form.code.toUpperCase(),
      discount: Number(form.discount),
      expiryDate: new Date(`${form.expiryDate}T23:59:59`).toISOString(),
      isActive: form.isActive,
    };
    try {
      if (editing) await api.patch(`/admin/vouchers/${editing.id}`, payload);
      else await api.post('/admin/vouchers', payload);
      toast.success(t('admin.vouchers.saved'));
      setModalOpen(false);
      await load();
    } catch (requestError) {
      setFormError(apiErrorMessage(requestError, lang));
    } finally {
      setSaving(false);
    }
  };

  const toggleActive = async (voucher: Voucher) => {
    try {
      await api.patch(`/admin/vouchers/${voucher.id}`, { isActive: !voucher.isActive });
      await load();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await api.delete(`/admin/vouchers/${deleteTarget.id}`);
      toast.success(t('admin.vouchers.deleted'));
      setDeleteTarget(null);
      await load();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setDeleting(false);
    }
  };

  const isExpired = (voucher: Voucher) => new Date(voucher.expiryDate).getTime() < Date.now();

  return (
    <div>
      <PageHeader
        eyebrow={t('nav.admin')}
        title={t('admin.vouchers.title')}
        subtitle={t('admin.vouchers.subtitle')}
        action={
          <Button onClick={openCreate} icon={Plus}>
            {t('admin.vouchers.add')}
          </Button>
        }
      />

      {loading ? (
        <Spinner label={t('common.loading')} />
      ) : error ? (
        <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
      ) : (
        <div className="card overflow-x-auto">
          <table className="w-full min-w-[680px] text-sm">
            <thead>
              <tr className="border-b border-cream-200 bg-cream-100/60 text-[11px] uppercase tracking-wider text-ink-600">
                <th className="px-5 py-3 text-start font-semibold">{t('admin.vouchers.code')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('admin.vouchers.discount')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('admin.vouchers.expiry')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('common.status')}</th>
                <th className="px-5 py-3 text-end font-semibold">{t('common.actions')}</th>
              </tr>
            </thead>
            <tbody>
              {vouchers.map((voucher) => (
                <tr key={voucher.id} className="border-b border-cream-200/70 last:border-0 hover:bg-cream-100/40">
                  <td className="px-5 py-3 font-mono text-sm font-semibold" dir="ltr">
                    {voucher.code}
                  </td>
                  <td className="px-3 py-3 tabular-nums">{voucher.discount}%</td>
                  <td className="px-3 py-3 text-xs text-ink-600">{formatDateTime(voucher.expiryDate, lang)}</td>
                  <td className="px-3 py-3">
                    {isExpired(voucher) ? (
                      <Badge tone="danger">{t('admin.vouchers.expired')}</Badge>
                    ) : (
                      <button type="button" onClick={() => toggleActive(voucher)} className="transition hover:opacity-80">
                        <Badge tone={voucher.isActive ? 'success' : 'neutral'}>
                          {voucher.isActive ? t('common.active') : t('common.inactive')}
                        </Badge>
                      </button>
                    )}
                  </td>
                  <td className="px-5 py-3">
                    <div className="flex justify-end gap-1.5">
                      <Button variant="ghost" size="sm" icon={Pencil} onClick={() => openEdit(voucher)} aria-label={t('common.edit')} />
                      <Button
                        variant="ghost"
                        size="sm"
                        icon={Trash2}
                        onClick={() => setDeleteTarget(voucher)}
                        className="text-red-600 hover:bg-red-50"
                        aria-label={t('common.delete')}
                      />
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <Modal
        open={modalOpen}
        title={editing ? t('admin.vouchers.edit') : t('admin.vouchers.add')}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              {t('common.cancel')}
            </Button>
            <Button form="voucher-form" type="submit" loading={saving}>
              {t('common.save')}
            </Button>
          </>
        }
      >
        <form id="voucher-form" onSubmit={save} className="space-y-4">
          <Field label={t('admin.vouchers.code')}>
            <Input
              dir="ltr"
              required
              minLength={3}
              maxLength={20}
              value={form.code}
              onChange={(event) => setForm({ ...form, code: event.target.value.toUpperCase().replace(/[^A-Z0-9]/g, '') })}
              placeholder="WELCOME10"
            />
          </Field>
          <div className="grid grid-cols-2 gap-4">
            <Field label={t('admin.vouchers.discount')}>
              <Input
                type="number"
                min={1}
                max={90}
                required
                value={form.discount}
                onChange={(event) => setForm({ ...form, discount: event.target.value })}
              />
            </Field>
            <Field label={t('admin.vouchers.expiry')}>
              <Input type="date" required value={form.expiryDate} onChange={(event) => setForm({ ...form, expiryDate: event.target.value })} />
            </Field>
          </div>
          <label className="flex items-center gap-2 text-sm">
            <input
              type="checkbox"
              className="h-4 w-4 rounded border-cream-300 text-gold focus:ring-gold"
              checked={form.isActive}
              onChange={(event) => setForm({ ...form, isActive: event.target.checked })}
            />
            {t('common.active')}
          </label>

          {formError ? <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{formError}</p> : null}
        </form>
      </Modal>

      <Modal
        open={Boolean(deleteTarget)}
        title={t('common.delete')}
        onClose={() => setDeleteTarget(null)}
        footer={
          <>
            <Button variant="outline" onClick={() => setDeleteTarget(null)}>
              {t('common.cancel')}
            </Button>
            <Button variant="danger" loading={deleting} onClick={confirmDelete}>
              {t('common.delete')}
            </Button>
          </>
        }
      >
        <p className="text-sm leading-7 text-ink-600">{t('admin.vouchers.deleteConfirm')}</p>
      </Modal>
    </div>
  );
}
