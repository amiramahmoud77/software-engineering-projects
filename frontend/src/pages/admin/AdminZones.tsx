import { useCallback, useEffect, useState } from 'react';
import { ImageOff, Pencil, Plus, Trash2 } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { useToast } from '../../context/ToastContext';
import type { Zone } from '../../lib/types';
import { Badge, Button, Field, Input, Modal, PageHeader, Select, Spinner, Textarea } from '../../components/ui';

type FormState = {
  name: string;
  nameEn: string;
  description: string;
  descriptionEn: string;
  image: string;
  status: string;
};

const emptyForm: FormState = {
  name: '',
  nameEn: '',
  description: '',
  descriptionEn: '',
  image: '/images/zone-indoor.jpg',
  status: 'ACTIVE',
};

export default function AdminZones() {
  const { t, lang } = useI18n();
  const toast = useToast();
  const [zones, setZones] = useState<Zone[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<Zone | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<Zone | null>(null);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const response = await api.get('/admin/zones');
      setZones(response.data.zones as Zone[]);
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
    setForm(emptyForm);
    setFormError('');
    setModalOpen(true);
  };

  const openEdit = (zone: Zone) => {
    setEditing(zone);
    setForm({
      name: zone.name,
      nameEn: zone.nameEn || '',
      description: zone.description || '',
      descriptionEn: zone.descriptionEn || '',
      image: zone.image || '',
      status: zone.status,
    });
    setFormError('');
    setModalOpen(true);
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    setSaving(true);
    setFormError('');
    try {
      if (editing) await api.patch(`/admin/zones/${editing.id}`, form);
      else await api.post('/admin/zones', form);
      toast.success(t('admin.zones.saved'));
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
      await api.delete(`/admin/zones/${deleteTarget.id}`);
      toast.success(t('admin.zones.deleted'));
      setDeleteTarget(null);
      await load();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div>
      <PageHeader
        eyebrow={t('nav.admin')}
        title={t('admin.zones.title')}
        subtitle={t('admin.zones.subtitle')}
        action={
          <Button onClick={openCreate} icon={Plus}>
            {t('admin.zones.add')}
          </Button>
        }
      />

      {loading ? (
        <Spinner label={t('common.loading')} />
      ) : error ? (
        <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error}</div>
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
          {zones.map((zone) => (
            <article key={zone.id} className="card overflow-hidden">
              {zone.image ? (
                <img src={zone.image} alt="" className="h-36 w-full object-cover" loading="lazy" />
              ) : (
                <div className="flex h-36 items-center justify-center bg-cream-100 text-ink-600/40">
                  <ImageOff size={26} />
                </div>
              )}
              <div className="p-5">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <h3 className="text-base font-semibold">{lang === 'en' ? zone.nameEn || zone.name : zone.name}</h3>
                    <p className="text-[11px] text-ink-600/70">{zone.nameEn}</p>
                  </div>
                  <Badge tone={zone.status === 'ACTIVE' ? 'success' : 'neutral'}>
                    {zone.status === 'ACTIVE' ? t('common.active') : t('common.inactive')}
                  </Badge>
                </div>
                <p className="mt-2 line-clamp-2 text-xs leading-6 text-ink-600">
                  {lang === 'en' ? zone.descriptionEn || zone.description : zone.description}
                </p>
                <div className="mt-4 flex items-center justify-between border-t border-cream-200 pt-3">
                  <span className="text-xs text-ink-600">
                    {zone.tablesCount ?? 0} {t('admin.zones.tables')}
                  </span>
                  <div className="flex gap-1.5">
                    <Button variant="ghost" size="sm" icon={Pencil} onClick={() => openEdit(zone)} aria-label={t('common.edit')} />
                    <Button
                      variant="ghost"
                      size="sm"
                      icon={Trash2}
                      onClick={() => setDeleteTarget(zone)}
                      className="text-red-600 hover:bg-red-50"
                      aria-label={t('common.delete')}
                    />
                  </div>
                </div>
              </div>
            </article>
          ))}
        </div>
      )}

      <Modal
        open={modalOpen}
        title={editing ? t('admin.zones.edit') : t('admin.zones.add')}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              {t('common.cancel')}
            </Button>
            <Button form="zone-form" type="submit" loading={saving}>
              {t('common.save')}
            </Button>
          </>
        }
      >
        <form id="zone-form" onSubmit={save} className="space-y-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('admin.zones.name')}>
              <Input required value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} />
            </Field>
            <Field label={t('admin.zones.nameEn')}>
              <Input dir="ltr" value={form.nameEn} onChange={(event) => setForm({ ...form, nameEn: event.target.value })} />
            </Field>
          </div>

          <Field label={t('admin.zones.description')}>
            <Textarea value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} />
          </Field>
          <Field label={t('admin.zones.descriptionEn')}>
            <Textarea dir="ltr" value={form.descriptionEn} onChange={(event) => setForm({ ...form, descriptionEn: event.target.value })} />
          </Field>

          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('admin.zones.image')}>
              <Input dir="ltr" value={form.image} onChange={(event) => setForm({ ...form, image: event.target.value })} placeholder="/images/zone-indoor.jpg" />
            </Field>
            <Field label={t('common.status')}>
              <Select value={form.status} onChange={(event) => setForm({ ...form, status: event.target.value })}>
                <option value="ACTIVE">{t('common.active')}</option>
                <option value="INACTIVE">{t('common.inactive')}</option>
              </Select>
            </Field>
          </div>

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
        <p className="text-sm leading-7 text-ink-600">{t('admin.zones.deleteConfirm')}</p>
      </Modal>
    </div>
  );
}
