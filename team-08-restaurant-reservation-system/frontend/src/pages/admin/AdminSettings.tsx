import { useCallback, useEffect, useState } from 'react';
import { MessageSquareQuote, Pencil, Plus, Save, Trash2 } from 'lucide-react';
import { api, apiErrorMessage } from '../../lib/api';
import { useI18n } from '../../lib/i18n';
import { useSite } from '../../context/SiteContext';
import { useToast } from '../../context/ToastContext';
import type { SiteSettings, Testimonial } from '../../lib/types';
import { Button, Field, Input, Modal, PageHeader, Spinner, Textarea } from '../../components/ui';

type TestimonialForm = { name: string; context: string; message: string; messageEn: string; rating: string; isActive: boolean };

const emptyTestimonial: TestimonialForm = { name: '', context: '', message: '', messageEn: '', rating: '5', isActive: true };

export default function AdminSettings() {
  const { t, lang } = useI18n();
  const toast = useToast();
  const { refresh: refreshSite } = useSite();

  const [settings, setSettings] = useState<SiteSettings | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const [testimonials, setTestimonials] = useState<Testimonial[]>([]);
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<Testimonial | null>(null);
  const [form, setForm] = useState<TestimonialForm>(emptyTestimonial);
  const [formError, setFormError] = useState('');
  const [savingReview, setSavingReview] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Testimonial | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [settingsResponse, testimonialsResponse] = await Promise.all([
        api.get('/admin/settings'),
        api.get('/admin/testimonials'),
      ]);
      setSettings(settingsResponse.data.settings as SiteSettings);
      setTestimonials(testimonialsResponse.data.testimonials as Testimonial[]);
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

  const update = <K extends keyof SiteSettings>(key: K, value: SiteSettings[K]) => {
    setSettings((current) => (current ? { ...current, [key]: value } : current));
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!settings) return;
    setSaving(true);
    try {
      const response = await api.put('/admin/settings', settings);
      setSettings(response.data.settings as SiteSettings);
      await refreshSite();
      toast.success(t('admin.settings.saved'));
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    } finally {
      setSaving(false);
    }
  };

  const openCreateReview = () => {
    setEditing(null);
    setForm(emptyTestimonial);
    setFormError('');
    setModalOpen(true);
  };

  const openEditReview = (review: Testimonial) => {
    setEditing(review);
    setForm({
      name: review.name,
      context: review.context,
      message: review.message,
      messageEn: review.messageEn,
      rating: String(review.rating),
      isActive: review.isActive,
    });
    setFormError('');
    setModalOpen(true);
  };

  const saveReview = async (event: React.FormEvent) => {
    event.preventDefault();
    setSavingReview(true);
    setFormError('');
    const payload = {
      name: form.name,
      context: form.context,
      message: form.message,
      messageEn: form.messageEn,
      rating: Number(form.rating),
      isActive: form.isActive,
    };
    try {
      if (editing) await api.patch(`/admin/testimonials/${editing.id}`, payload);
      else await api.post('/admin/testimonials', payload);
      toast.success(t('admin.settings.testimonialSaved'));
      setModalOpen(false);
      await load();
      await refreshSite();
    } catch (requestError) {
      setFormError(apiErrorMessage(requestError, lang));
    } finally {
      setSavingReview(false);
    }
  };

  const deleteReview = async () => {
    if (!deleteTarget) return;
    try {
      await api.delete(`/admin/testimonials/${deleteTarget.id}`);
      toast.success(t('admin.settings.testimonialDeleted'));
      setDeleteTarget(null);
      await load();
      await refreshSite();
    } catch (requestError) {
      toast.error(apiErrorMessage(requestError, lang));
    }
  };

  if (loading) return <Spinner label={t('common.loading')} />;
  if (error || !settings) {
    return <div className="rounded-xl border border-red-200 bg-red-50 px-5 py-4 text-sm text-red-700">{error || t('common.error')}</div>;
  }

  return (
    <div>
      <PageHeader eyebrow={t('nav.admin')} title={t('admin.settings.title')} subtitle={t('admin.settings.subtitle')} />

      <form onSubmit={save} className="space-y-5">
        <section className="card p-6">
          <h2 className="text-sm font-semibold">{t('admin.settings.title')}</h2>
          <div className="mt-5 grid gap-4 sm:grid-cols-2">
            <Field label={t('admin.settings.restaurantName')}>
              <Input value={settings.restaurantName} onChange={(event) => update('restaurantName', event.target.value)} required />
            </Field>
            <Field label={t('admin.settings.restaurantNameEn')}>
              <Input dir="ltr" value={settings.restaurantNameEn} onChange={(event) => update('restaurantNameEn', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.tagline')}>
              <Input value={settings.tagline} onChange={(event) => update('tagline', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.taglineEn')}>
              <Input dir="ltr" value={settings.taglineEn} onChange={(event) => update('taglineEn', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.phone')}>
              <Input dir="ltr" value={settings.phone} onChange={(event) => update('phone', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.email')}>
              <Input dir="ltr" value={settings.email} onChange={(event) => update('email', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.address')}>
              <Input value={settings.address} onChange={(event) => update('address', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.addressEn')}>
              <Input dir="ltr" value={settings.addressEn} onChange={(event) => update('addressEn', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.workingHours')}>
              <Input value={settings.workingHours} onChange={(event) => update('workingHours', event.target.value)} />
            </Field>
            <Field label={t('admin.settings.workingHoursEn')}>
              <Input dir="ltr" value={settings.workingHoursEn} onChange={(event) => update('workingHoursEn', event.target.value)} />
            </Field>
          </div>
        </section>

        <section className="card p-6">
          <h2 className="text-sm font-semibold">{t('home.policy.title')}</h2>
          <div className="mt-5 grid gap-4 sm:grid-cols-3">
            <Field label={t('admin.settings.depositDefault')}>
              <Input
                type="number"
                min={0}
                value={settings.depositDefault}
                onChange={(event) => update('depositDefault', Number(event.target.value))}
              />
            </Field>
            <Field label={t('admin.settings.cancellationHours')}>
              <Input
                type="number"
                min={0}
                max={168}
                value={settings.cancellationHours}
                onChange={(event) => update('cancellationHours', Number(event.target.value))}
              />
            </Field>
            <Field label={t('admin.settings.maxAdvanceDays')}>
              <Input
                type="number"
                min={1}
                max={365}
                value={settings.maxAdvanceDays}
                onChange={(event) => update('maxAdvanceDays', Number(event.target.value))}
              />
            </Field>
          </div>
          <div className="mt-4">
            <Field label={t('admin.settings.bookingPolicy')}>
              <Textarea value={settings.bookingPolicy} onChange={(event) => update('bookingPolicy', event.target.value)} />
            </Field>
          </div>
        </section>

        <Button type="submit" loading={saving} icon={Save}>
          {t('common.save')}
        </Button>
      </form>

      <section className="mt-8">
        <div className="mb-4 flex flex-wrap items-end justify-between gap-3">
          <div>
            <h2 className="flex items-center gap-2 text-base font-semibold">
              <MessageSquareQuote size={17} className="text-gold-dark" />
              {t('admin.settings.testimonials')}
            </h2>
            <p className="mt-1 text-xs text-ink-600">{t('admin.settings.testimonialsHint')}</p>
          </div>
          <Button variant="outline" size="sm" icon={Plus} onClick={openCreateReview}>
            {t('admin.settings.addTestimonial')}
          </Button>
        </div>

        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {testimonials.map((review) => (
            <article key={review.id} className="card p-5">
              <div className="flex items-start justify-between gap-2">
                <div>
                  <p className="text-sm font-semibold">{review.name}</p>
                  <p className="text-[11px] text-ink-600/70">{review.context}</p>
                </div>
                <div className="flex gap-1">
                  <Button variant="ghost" size="sm" icon={Pencil} onClick={() => openEditReview(review)} aria-label={t('common.edit')} />
                  <Button
                    variant="ghost"
                    size="sm"
                    icon={Trash2}
                    className="text-red-600 hover:bg-red-50"
                    onClick={() => setDeleteTarget(review)}
                    aria-label={t('common.delete')}
                  />
                </div>
              </div>
              <p className="mt-3 text-xs leading-6 text-ink-600">{review.message}</p>
              <p className="mt-2 text-[11px] text-gold-dark">{'★'.repeat(review.rating)}</p>
            </article>
          ))}
        </div>
      </section>

      <Modal
        open={modalOpen}
        title={editing ? t('common.edit') : t('admin.settings.addTestimonial')}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              {t('common.cancel')}
            </Button>
            <Button form="review-form" type="submit" loading={savingReview}>
              {t('common.save')}
            </Button>
          </>
        }
      >
        <form id="review-form" onSubmit={saveReview} className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <Field label={t('admin.settings.testimonialName')}>
              <Input required value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} />
            </Field>
            <Field label={t('admin.settings.testimonialContext')}>
              <Input value={form.context} onChange={(event) => setForm({ ...form, context: event.target.value })} />
            </Field>
          </div>
          <Field label={t('admin.settings.testimonialMessage')}>
            <Textarea required value={form.message} onChange={(event) => setForm({ ...form, message: event.target.value })} />
          </Field>
          <Field label={t('admin.settings.testimonialMessageEn')}>
            <Textarea dir="ltr" value={form.messageEn} onChange={(event) => setForm({ ...form, messageEn: event.target.value })} />
          </Field>
          <div className="grid grid-cols-2 items-end gap-4">
            <Field label={t('admin.settings.testimonialRating')}>
              <Input
                type="number"
                min={1}
                max={5}
                value={form.rating}
                onChange={(event) => setForm({ ...form, rating: event.target.value })}
              />
            </Field>
            <label className="flex items-center gap-2 pb-3 text-sm">
              <input
                type="checkbox"
                className="h-4 w-4 rounded border-cream-300 text-gold focus:ring-gold"
                checked={form.isActive}
                onChange={(event) => setForm({ ...form, isActive: event.target.checked })}
              />
              {t('common.active')}
            </label>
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
            <Button variant="danger" onClick={deleteReview}>
              {t('common.delete')}
            </Button>
          </>
        }
      >
        <p className="text-sm leading-7 text-ink-600">{deleteTarget ? deleteTarget.name : ''}</p>
      </Modal>
    </div>
  );
}
