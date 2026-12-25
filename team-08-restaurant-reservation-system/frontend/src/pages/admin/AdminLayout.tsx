import { useState } from 'react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import {
  CalendarRange,
  ExternalLink,
  Globe2,
  LayoutDashboard,
  LogOut,
  Menu,
  Settings,
  Table2,
  Tag,
  Users,
  X,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { useI18n } from '../../lib/i18n';
import { Logo } from '../../components/Logo';

export default function AdminLayout() {
  const { t, lang, toggleLang } = useI18n();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);

  const links = [
    { to: '/admin', label: t('admin.nav.overview'), icon: LayoutDashboard, end: true },
    { to: '/admin/reservations', label: t('admin.nav.reservations'), icon: CalendarRange },
    { to: '/admin/tables', label: t('admin.nav.tables'), icon: Table2 },
    { to: '/admin/zones', label: t('admin.nav.zones'), icon: Globe2 },
    { to: '/admin/customers', label: t('admin.nav.customers'), icon: Users },
    { to: '/admin/vouchers', label: t('admin.nav.vouchers'), icon: Tag },
    { to: '/admin/settings', label: t('admin.nav.settings'), icon: Settings },
  ];

  const handleLogout = async () => {
    await logout();
    navigate('/admin/login');
  };

  const nav = (
    <nav className="flex flex-col gap-1">
      {links.map((link) => (
        <NavLink
          key={link.to}
          to={link.to}
          end={link.end}
          onClick={() => setOpen(false)}
          className={({ isActive }) =>
            `flex items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-semibold transition ${
              isActive ? 'bg-gold text-ink' : 'text-cream/70 hover:bg-white/5 hover:text-cream'
            }`
          }
        >
          <link.icon size={17} />
          {link.label}
        </NavLink>
      ))}
    </nav>
  );

  return (
    <div className="min-h-screen bg-cream">
      <div className="flex">
        <aside className="sticky top-0 hidden h-screen w-64 shrink-0 flex-col justify-between bg-ink px-4 py-6 lg:flex">
          <div>
            <Link to="/admin" className="mb-8 block text-cream">
              <Logo />
            </Link>
            {nav}
          </div>
          <div className="space-y-2 border-t border-white/10 pt-4">
            <Link to="/" className="flex items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-semibold text-cream/70 hover:bg-white/5 hover:text-cream">
              <ExternalLink size={16} />
              {t('admin.nav.site')}
            </Link>
            <button
              type="button"
              onClick={toggleLang}
              className="flex w-full items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-semibold text-cream/70 hover:bg-white/5 hover:text-cream"
            >
              <Globe2 size={16} />
              {lang === 'ar' ? 'English' : 'العربية'}
            </button>
            <button
              type="button"
              onClick={handleLogout}
              className="flex w-full items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-semibold text-red-300 hover:bg-white/5"
            >
              <LogOut size={16} />
              {t('admin.logout')}
            </button>
          </div>
        </aside>
        <div className="min-w-0 flex-1">
          <header className="sticky top-0 z-20 flex h-16 items-center justify-between gap-3 border-b border-cream-200 bg-white/90 px-4 backdrop-blur lg:px-8">
            <div className="flex items-center gap-3">
              <button type="button" className="rounded-lg p-2 text-ink-600 hover:bg-cream-100 lg:hidden" onClick={() => setOpen(true)} aria-label="menu">
                <Menu size={20} />
              </button>
              <div>
                <p className="text-[11px] font-semibold uppercase tracking-widest text-gold-dark">{t('nav.admin')}</p>
                <p className="text-sm font-semibold">{user?.name}</p>
              </div>
            </div>
            <div className="flex items-center gap-2">
              <Link to="/" className="hidden items-center gap-1.5 text-xs font-semibold text-ink-600 hover:text-gold-dark sm:flex">
                <ExternalLink size={14} />
                {t('admin.nav.site')}
              </Link>
              <button
                type="button"
                onClick={toggleLang}
                className="rounded-full border border-cream-300 px-3 py-1.5 text-xs font-semibold text-ink-600 hover:border-gold"
              >
                {lang === 'ar' ? 'EN' : 'ع'}
              </button>
              <button type="button" onClick={handleLogout} className="rounded-full p-2 text-ink-600 hover:bg-cream-100" aria-label={t('admin.logout')}>
                <LogOut size={16} />
              </button>
            </div>
          </header>

          <main className="px-4 py-8 lg:px-8">
            <Outlet />
          </main>
        </div>
      </div>

      {open ? (
        <div className="fixed inset-0 z-30 lg:hidden">
          <div className="absolute inset-0 bg-ink/60" onClick={() => setOpen(false)} />
          <div className="absolute inset-y-0 start-0 w-72 bg-ink px-4 py-6">
            <div className="mb-6 flex items-center justify-between text-cream">
              <Logo />
              <button type="button" onClick={() => setOpen(false)} aria-label="close">
                <X size={20} />
              </button>
            </div>
            {nav}
            <div className="mt-6 border-t border-white/10 pt-4">
              <button type="button" onClick={handleLogout} className="flex w-full items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-semibold text-red-300">
                <LogOut size={16} />
                {t('admin.logout')}
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
