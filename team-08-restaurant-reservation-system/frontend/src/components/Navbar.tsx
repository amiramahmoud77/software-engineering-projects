import { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import { CalendarCheck, Languages, LayoutDashboard, LogOut, Menu, User, X } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { useI18n } from '../lib/i18n';
import { Logo } from './Logo';

export function Navbar() {
  const { t, toggleLang, lang } = useI18n();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);

  const links = [
    { to: '/', label: t('nav.home') },
    { to: '/tables', label: t('nav.tables') },
    { to: '/booking', label: t('nav.book') },
  ];

  const handleLogout = async () => {
    await logout();
    setOpen(false);
    navigate('/');
  };

  const linkClass = ({ isActive }: { isActive: boolean }) =>
    `text-sm font-semibold transition ${isActive ? 'text-gold-light' : 'text-cream/80 hover:text-cream'}`;

  return (
    <header className="sticky top-0 z-30 border-b border-white/10 bg-ink/95 backdrop-blur">
      <div className="container-page flex h-16 items-center justify-between gap-4">
        <Link to="/" className="text-cream" onClick={() => setOpen(false)}>
          <Logo />
        </Link>

        <nav className="hidden items-center gap-7 md:flex">
          {links.map((link) => (
            <NavLink key={link.to} to={link.to} className={linkClass} end={link.to === '/'}>
              {link.label}
            </NavLink>
          ))}
          {user ? (
            <NavLink to="/reservations" className={linkClass}>
              {t('nav.reservations')}
            </NavLink>
          ) : null}
        </nav>

        <div className="hidden items-center gap-3 md:flex">
          <button
            type="button"
            onClick={toggleLang}
            className="flex items-center gap-1.5 rounded-full border border-white/15 px-3 py-1.5 text-xs font-semibold text-cream/80 transition hover:border-gold/60 hover:text-cream"
          >
            <Languages size={14} />
            {t('common.language')}
          </button>

          {user ? (
            <>
              {user.role === 'ADMIN' ? (
                <Link to="/admin" className="flex items-center gap-1.5 text-xs font-semibold text-gold-light hover:text-gold">
                  <LayoutDashboard size={14} />
                  {t('nav.admin')}
                </Link>
              ) : null}
              <Link
                to="/profile"
                className="flex items-center gap-1.5 rounded-full border border-white/15 px-3 py-1.5 text-xs font-semibold text-cream/80 transition hover:border-gold/60 hover:text-cream"
              >
                <User size={14} />
                {user.name.split(' ')[0]}
              </Link>
              <button type="button" onClick={handleLogout} className="text-cream/60 transition hover:text-cream" aria-label={t('nav.logout')}>
                <LogOut size={16} />
              </button>
            </>
          ) : (
            <>
              <Link to="/login" className="text-sm font-semibold text-cream/80 transition hover:text-cream">
                {t('nav.login')}
              </Link>
              <Link to="/register" className="btn btn-sm bg-gold text-ink hover:bg-gold-light">
                {t('nav.register')}
              </Link>
            </>
          )}
        </div>

        <button type="button" className="text-cream md:hidden" onClick={() => setOpen((value) => !value)} aria-label="menu">
          {open ? <X size={22} /> : <Menu size={22} />}
        </button>
      </div>

      {open ? (
        <div className="border-t border-white/10 bg-ink px-4 pb-6 pt-3 md:hidden">
          <nav className="flex flex-col gap-1">
            {links.map((link) => (
              <NavLink
                key={link.to}
                to={link.to}
                end={link.to === '/'}
                onClick={() => setOpen(false)}
                className="rounded-lg px-3 py-2.5 text-sm font-semibold text-cream/85 hover:bg-white/5"
              >
                {link.label}
              </NavLink>
            ))}
            {user ? (
              <>
                <NavLink to="/reservations" onClick={() => setOpen(false)} className="rounded-lg px-3 py-2.5 text-sm font-semibold text-cream/85 hover:bg-white/5">
                  {t('nav.reservations')}
                </NavLink>
                <NavLink to="/profile" onClick={() => setOpen(false)} className="rounded-lg px-3 py-2.5 text-sm font-semibold text-cream/85 hover:bg-white/5">
                  {t('nav.profile')}
                </NavLink>
                {user.role === 'ADMIN' ? (
                  <NavLink to="/admin" onClick={() => setOpen(false)} className="rounded-lg px-3 py-2.5 text-sm font-semibold text-gold-light hover:bg-white/5">
                    {t('nav.admin')}
                  </NavLink>
                ) : null}
                <button type="button" onClick={handleLogout} className="flex items-center gap-2 rounded-lg px-3 py-2.5 text-start text-sm font-semibold text-cream/85 hover:bg-white/5">
                  <LogOut size={15} />
                  {t('nav.logout')}
                </button>
              </>
            ) : (
              <>
                <NavLink to="/login" onClick={() => setOpen(false)} className="rounded-lg px-3 py-2.5 text-sm font-semibold text-cream/85 hover:bg-white/5">
                  {t('nav.login')}
                </NavLink>
                <Link
                  to="/register"
                  onClick={() => setOpen(false)}
                  className="mt-2 flex items-center justify-center gap-2 rounded-full bg-gold px-4 py-2.5 text-sm font-semibold text-ink"
                >
                  <CalendarCheck size={16} />
                  {t('nav.register')}
                </Link>
              </>
            )}
            <button
              type="button"
              onClick={() => {
                toggleLang();
                setOpen(false);
              }}
              className="mt-2 flex items-center gap-2 rounded-lg border border-white/15 px-3 py-2.5 text-sm font-semibold text-cream/80"
            >
              <Languages size={15} />
              {lang === 'ar' ? 'English' : 'العربية'}
            </button>
          </nav>
        </div>
      ) : null}
    </header>
  );
}
