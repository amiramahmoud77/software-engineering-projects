import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react';
import { Loader2, X, type LucideIcon } from 'lucide-react';

type Variant = 'primary' | 'gold' | 'outline' | 'ghost' | 'danger';

type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: Variant;
  size?: 'sm' | 'md';
  loading?: boolean;
  icon?: LucideIcon;
};

const variants: Record<Variant, string> = {
  primary: 'btn-primary',
  gold: 'btn-gold',
  outline: 'btn-outline',
  ghost: 'btn-ghost',
  danger: 'btn-danger',
};

export function Button({ variant = 'primary', size = 'md', loading, icon: Icon, className = '', children, disabled, ...rest }: ButtonProps) {
  return (
    <button
      className={`${variants[variant]} ${size === 'sm' ? 'btn-sm' : ''} ${className}`}
      disabled={disabled || loading}
      {...rest}
    >
      {loading ? <Loader2 size={16} className="animate-spin" /> : Icon ? <Icon size={16} /> : null}
      {children}
    </button>
  );
}

type FieldProps = {
  label?: string;
  hint?: string;
  error?: string;
  children: ReactNode;
};

export function Field({ label, hint, error, children }: FieldProps) {
  return (
    <label className="block">
      {label ? <span className="label">{label}</span> : null}
      {children}
      {hint && !error ? <span className="mt-1 block text-[11px] text-ink-600/70">{hint}</span> : null}
      {error ? <span className="mt-1 block text-[11px] font-semibold text-red-600">{error}</span> : null}
    </label>
  );
}

export function Input(props: InputHTMLAttributes<HTMLInputElement>) {
  const { className = '', ...rest } = props;
  return <input className={`input ${className}`} {...rest} />;
}

export function Select(props: SelectHTMLAttributes<HTMLSelectElement>) {
  const { className = '', children, ...rest } = props;
  return (
    <select className={`input ${className}`} {...rest}>
      {children}
    </select>
  );
}

export function Textarea(props: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const { className = '', ...rest } = props;
  return <textarea className={`input min-h-[110px] resize-y ${className}`} {...rest} />;
}

export function Badge({ tone = 'neutral', children }: { tone?: 'neutral' | 'success' | 'warning' | 'danger' | 'info'; children: ReactNode }) {
  const tones = {
    neutral: 'bg-cream-100 text-ink-600',
    success: 'bg-emerald-50 text-emerald-700',
    warning: 'bg-amber-50 text-amber-700',
    danger: 'bg-red-50 text-red-700',
    info: 'bg-sky-50 text-sky-700',
  };
  return <span className={`badge ${tones[tone]}`}>{children}</span>;
}

export function Spinner({ label }: { label?: string }) {
  return (
    <div className="flex items-center justify-center gap-3 py-12 text-sm text-ink-600">
      <Loader2 size={18} className="animate-spin" />
      {label ? <span>{label}</span> : null}
    </div>
  );
}

export function EmptyState({ icon: Icon, title, text, action }: { icon: LucideIcon; title: string; text?: string; action?: ReactNode }) {
  return (
    <div className="flex flex-col items-center justify-center rounded-2xl border border-dashed border-cream-300 bg-white/60 px-6 py-14 text-center">
      <span className="mb-4 rounded-full bg-cream-100 p-4 text-gold-dark">
        <Icon size={26} />
      </span>
      <p className="text-base font-semibold text-ink">{title}</p>
      {text ? <p className="mt-1 max-w-sm text-sm text-ink-600">{text}</p> : null}
      {action ? <div className="mt-5">{action}</div> : null}
    </div>
  );
}

export function Modal({ open, title, onClose, children, footer, wide }: { open: boolean; title: string; onClose: () => void; children: ReactNode; footer?: ReactNode; wide?: boolean }) {
  if (!open) return null;
  return (
    <div className="fixed inset-0 z-40 flex items-start justify-center overflow-y-auto bg-ink/50 px-4 py-10 backdrop-blur-sm">
      <div className={`w-full ${wide ? 'max-w-3xl' : 'max-w-lg'} animate-fade-up rounded-2xl bg-white shadow-card`}>
        <div className="flex items-center justify-between border-b border-cream-200 px-6 py-4">
          <h3 className="text-lg font-semibold">{title}</h3>
          <button type="button" onClick={onClose} className="rounded-full p-1.5 text-ink-600 transition hover:bg-cream-100" aria-label="close">
            <X size={18} />
          </button>
        </div>
        <div className="px-6 py-5">{children}</div>
        {footer ? <div className="flex flex-wrap justify-end gap-2 border-t border-cream-200 px-6 py-4">{footer}</div> : null}
      </div>
    </div>
  );
}

export function StatCard({ label, value, icon: Icon, tone = 'default', hint }: { label: string; value: string | number; icon: LucideIcon; tone?: 'default' | 'gold' | 'dark'; hint?: string }) {
  const tones = {
    default: 'bg-white text-ink border-cream-200',
    gold: 'bg-gold/10 text-ink border-gold/30',
    dark: 'bg-ink text-cream border-ink',
  };
  return (
    <div className={`rounded-2xl border p-5 shadow-soft ${tones[tone]}`}>
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className={`text-xs font-semibold ${tone === 'dark' ? 'text-cream/70' : 'text-ink-600'}`}>{label}</p>
          <p className="mt-2 text-2xl font-bold tabular-nums">{value}</p>
          {hint ? <p className={`mt-1 text-[11px] ${tone === 'dark' ? 'text-cream/60' : 'text-ink-600/70'}`}>{hint}</p> : null}
        </div>
        <span className={`rounded-xl p-2.5 ${tone === 'dark' ? 'bg-white/10' : 'bg-cream-100 text-gold-dark'}`}>
          <Icon size={18} />
        </span>
      </div>
    </div>
  );
}

export function PageHeader({ eyebrow, title, subtitle, action }: { eyebrow?: string; title: string; subtitle?: string; action?: ReactNode }) {
  return (
    <div className="mb-8 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        {eyebrow ? <span className="section-eyebrow">{eyebrow}</span> : null}
        <h1 className="text-2xl font-semibold sm:text-3xl">{title}</h1>
        {subtitle ? <p className="mt-2 max-w-xl text-sm leading-6 text-ink-600">{subtitle}</p> : null}
      </div>
      {action}
    </div>
  );
}
