import { useCallback, useEffect, useState } from 'react';
import { Pencil, Plus, Trash2 } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { useToast } from '../../context/ToastContext';
import { formatMoney } from '../../lib/format';
import type { RestaurantTable, Zone } from '../../lib/types';
import { Badge, Button, Field, Input, Modal, PageHeader, Select, Spinner, Textarea } from '../../components/ui';

type FormState = {
  tableNumber: string;
  capacity: string;
  deposit: string;
  zoneId: string;
  status: string;
  image: string;
  note: string;
};

const emptyForm: FormState = {
  tableNumber: '',
  capacity: '4',
  deposit: '150',
  zoneId: '',
  status: 'AVAILABLE',
  image: '/images/table-1.jpg',
  note: '',
};

export default function AdminTables() {
  const { t, lang } = useI18n();
  const toast = useToast();
  const [tables, setTables] = useState<RestaurantTable[]>([]);
  const [zones, setZones] = useState<Zone[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<RestaurantTable | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<RestaurantTable | null>(null);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [tablesResponse, zonesResponse] = await Promise.all([api.get('/admin/tables'), api.get('/admin/zones')]);
      setTables(tablesResponse.data.tables as RestaurantTable[]);
      setZones(zonesResponse.data.zones as Zone[]);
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
    setForm({ ...emptyForm, zoneId: zones[0] ? String(zones[0].id) : '' });
    setFormError('');
    setModalOpen(true);
  };

  const openEdit = (table: RestaurantTable) => {
    setEditing(table);
    setForm({
      tableNumber: String(table.tableNumber),
      capacity: String(table.capacity),
      deposit: String(table.deposit),
      zoneId: String(table.zone.id),
      status: table.status,
      image: table.image,
      note: table.note,
    });
    setFormError('');
    setModalOpen(true);
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    setSaving(true);
    setFormError('');
    const payload = {
      tableNumber: Number(form.tableNumber),
      capacity: Number(form.capacity),
      deposit: Number(form.deposit),
      zoneId: Number(form.zoneId),
      status: form.status,
      image: form.image,
      note: form.note,
    };
    try {
      if (editing) await api.patch(`/admin/tables/${editing.id}`, payload);
      else await api.post('/admin/tables', payload);
      toast.success(t('admin.tables.saved'));
      setModalOpen(false);
      await load();
    } catch (requestError) {
      setFormError(apiErrorMessage(requestError, lang));
    } finally {
      setSaving(false);
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await api.delete(`/admin/tables/${deleteTarget.id}`);
      toast.success(t('admin.tables.deleted'));
      setDeleteTarget(null);
      await load();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setDeleting(false);
    }
  };

  const statusTone = (status: string) => (status === 'AVAILABLE' ? 'success' : status === 'MAINTENANCE' ? 'warning' : 'neutral');

  return (
    <div>
      <PageHeader
        eyebrow={t('nav.admin')}
        title={t('admin.tables.title')}
        subtitle={t('admin.tables.subtitle')}
        action={
          <Button onClick={openCreate} icon={Plus}>
            {t('admin.tables.add')}
          </Button>
        }
      />

      {loading ? (
        <Spinner label={t('common.loading')} />
      ) : error ? (
        <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
      ) : (
        <div className="card overflow-x-auto">
          <table className="w-full min-w-[760px] text-sm">
            <thead>
              <tr className="border-b border-cream-200 bg-cream-100/60 text-[11px] uppercase tracking-wider text-ink-600">
                <th className="px-5 py-3 text-start font-semibold">{t('common.tableNumber')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('common.zone')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('common.capacity')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('common.deposit')}</th>
                <th className="px-3 py-3 text-start font-semibold">{t('common.status')}</th>
                <th className="px-5 py-3 text-end font-semibold">{t('common.actions')}</th>
              </tr>
            </thead>
            <tbody>
              {tables.map((table) => (
                <tr key={table.id} className="border-b border-cream-200/70 last:border-0 hover:bg-cream-100/40">
                  <td className="px-5 py-3">
                    <div className="flex items-center gap-3">
                      <img src={table.image || '/images/table-1.jpg'} alt="" className="h-10 w-14 rounded-lg object-cover" loading="lazy" />
                      <span className="font-semibold">
                        {t('common.table')} {table.tableNumber}
                      </span>
                    </div>
                  </td>
                  <td className="px-3 py-3 text-ink-600">{lang === 'en' ? table.zone.nameEn || table.zone.name : table.zone.name}</td>
                  <td className="px-3 py-3 tabular-nums">{table.capacity}</td>
                  <td className="px-3 py-3 tabular-nums">{formatMoney(table.deposit, lang)}</td>
                  <td className="px-3 py-3">
                    <Badge tone={statusTone(table.status)}>{t(`admin.tables.status.${table.status}` as never)}</Badge>
                  </td>
                  <td className="px-5 py-3">
                    <div className="flex justify-end gap-1.5">
                      <Button variant="ghost" size="sm" icon={Pencil} onClick={() => openEdit(table)} aria-label={t('common.edit')} />
                      <Button
                        variant="ghost"
                        size="sm"
                        icon={Trash2}
                        onClick={() => setDeleteTarget(table)}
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
        title={editing ? t('admin.tables.edit') : t('admin.tables.add')}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              {t('common.cancel')}
            </Button>
            <Button form="table-form" type="submit" loading={saving}>
              {t('common.save')}
            </Button>
          </>
        }
      >
        <form id="table-form" onSubmit={save} className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <Field label={t('common.tableNumber')}>
              <Input
                type="number"
                min={1}
                required
                value={form.tableNumber}
                onChange={(event) => setForm({ ...form, tableNumber: event.target.value })}
              />
            </Field>
            <Field label={t('common.capacity')}>
              <Input
                type="number"
                min={1}
                max={30}
                required
                value={form.capacity}
                onChange={(event) => setForm({ ...form, capacity: event.target.value })}
              />
            </Field>
            <Field label={t('common.deposit')}>
              <Input
                type="number"
                min={0}
                required
                value={form.deposit}
                onChange={(event) => setForm({ ...form, deposit: event.target.value })}
              />
            </Field>
            <Field label={t('common.zone')}>
              <Select value={form.zoneId} onChange={(event) => setForm({ ...form, zoneId: event.target.value })} required>
                <option value="">—</option>
                {zones.map((zone) => (
                  <option key={zone.id} value={zone.id}>
                    {lang === 'en' ? zone.nameEn || zone.name : zone.name}
                  </option>
                ))}
              </Select>
            </Field>
          </div>

          <Field label={t('common.status')}>
            <Select value={form.status} onChange={(event) => setForm({ ...form, status: event.target.value })}>
              <option value="AVAILABLE">{t('admin.tables.status.AVAILABLE')}</option>
              <option value="MAINTENANCE">{t('admin.tables.status.MAINTENANCE')}</option>
              <option value="INACTIVE">{t('admin.tables.status.INACTIVE')}</option>
            </Select>
          </Field>

          <Field label={t('admin.tables.image')}>
            <Input value={form.image} onChange={(event) => setForm({ ...form, image: event.target.value })} dir="ltr" placeholder="/images/table-1.jpg" />
          </Field>

          <Field label={t('admin.tables.note')}>
            <Textarea value={form.note} onChange={(event) => setForm({ ...form, note: event.target.value })} />
          </Field>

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
        <p className="text-sm leading-7 text-ink-600">{t('admin.tables.deleteConfirm')}</p>
        {deleteTarget ? (
          <p className="mt-2 text-sm font-semibold">
            {t('common.table')} {deleteTarget.tableNumber}
          </p>
        ) : null}
      </Modal>
    </div>
  );
}
