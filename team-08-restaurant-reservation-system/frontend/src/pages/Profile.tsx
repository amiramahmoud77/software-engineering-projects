import { useState } from 'react';
import { KeyRound, Save, UserCog } from 'lucide-react';
import { api, apiErrorMessage } from '../lib/api';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { useI18n } from '../lib/i18n';
import { Button, Field, Input, PageHeader } from '../components/ui';

export default function Profile() {
  const { t, lang } = useI18n();
  const { user, refresh } = useAuth();
  const toast = useToast();

  const [profile, setProfile] = useState({ name: user?.name || '', email: user?.email || '', phone: user?.phone || '' });
  const [savingProfile, setSavingProfile] = useState(false);
  const [profileError, setProfileError] = useState('');

  const [passwords, setPasswords] = useState({ currentPassword: '', newPassword: '', confirmPassword: '' });
  const [savingPassword, setSavingPassword] = useState(false);
  const [passwordError, setPasswordError] = useState('');

  const saveProfile = async (event: React.FormEvent) => {
    event.preventDefault();
    setSavingProfile(true);
    setProfileError('');
    try {
      await api.patch('/auth/profile', profile);
      await refresh();
      toast.success(t('profile.saved'));
    } catch (error) {
      setProfileError(apiErrorMessage(error, lang));
    } finally {
      setSavingProfile(false);
    }
  };

  const savePassword = async (event: React.FormEvent) => {
    event.preventDefault();
    setPasswordError('');
    if (passwords.newPassword !== passwords.confirmPassword) {
      setPasswordError(t('profile.passwordMismatch'));
      return;
    }
    setSavingPassword(true);
    try {
      await api.post('/auth/change-password', {
        currentPassword: passwords.currentPassword,
        newPassword: passwords.newPassword,
      });
      setPasswords({ currentPassword: '', newPassword: '', confirmPassword: '' });
      toast.success(t('profile.passwordChanged'));
    } catch (error) {
      setPasswordError(apiErrorMessage(error, lang));
    } finally {
      setSavingPassword(false);
    }
  };

  return (
    <div className="container-page py-12">
      <PageHeader eyebrow={t('nav.profile')} title={t('profile.title')} subtitle={t('profile.subtitle')} />

      <div className="grid gap-6 lg:grid-cols-2">
        <form onSubmit={saveProfile} className="card p-6">
          <h2 className="flex items-center gap-2 text-base font-semibold">
            <UserCog size={17} className="text-gold-dark" />
            {t('profile.info')}
          </h2>

          <div className="mt-5 space-y-4">
            <Field label={t('profile.name')}>
              <Input value={profile.name} onChange={(event) => setProfile({ ...profile, name: event.target.value })} required minLength={2} />
            </Field>
            <Field label={t('profile.email')}>
              <Input
                type="email"
                dir="ltr"
                value={profile.email}
                onChange={(event) => setProfile({ ...profile, email: event.target.value })}
                required
              />
            </Field>
            <Field label={t('profile.phone')}>
              <Input dir="ltr" value={profile.phone} onChange={(event) => setProfile({ ...profile, phone: event.target.value })} required />
            </Field>
          </div>

          {profileError ? <p className="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{profileError}</p> : null}

          <Button type="submit" className="mt-6" loading={savingProfile} icon={Save}>
            {t('profile.save')}
          </Button>
        </form>

        <form onSubmit={savePassword} className="card p-6">
          <h2 className="flex items-center gap-2 text-base font-semibold">
            <KeyRound size={17} className="text-gold-dark" />
            {t('profile.password')}
          </h2>

          <div className="mt-5 space-y-4">
            <Field label={t('profile.currentPassword')}>
              <Input
                type="password"
                autoComplete="current-password"
                value={passwords.currentPassword}
                onChange={(event) => setPasswords({ ...passwords, currentPassword: event.target.value })}
                required
              />
            </Field>
            <Field label={t('profile.newPassword')}>
              <Input
                type="password"
                autoComplete="new-password"
                minLength={8}
                value={passwords.newPassword}
                onChange={(event) => setPasswords({ ...passwords, newPassword: event.target.value })}
                required
              />
            </Field>
            <Field label={t('profile.confirmPassword')}>
              <Input
                type="password"
                autoComplete="new-password"
                minLength={8}
                value={passwords.confirmPassword}
                onChange={(event) => setPasswords({ ...passwords, confirmPassword: event.target.value })}
                required
              />
            </Field>
          </div>

          {passwordError ? <p className="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{passwordError}</p> : null}

          <Button type="submit" variant="outline" className="mt-6" loading={savingPassword} icon={KeyRound}>
            {t('profile.changePassword')}
          </Button>
        </form>
      </div>
    </div>
  );
}
