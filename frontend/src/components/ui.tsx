import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode, SelectHTMLAttributes } from 'react'

export function PageHeader({ title, subtitle, actions }: { title: string; subtitle?: string; actions?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 className="font-display text-2xl font-700 tracking-tight text-ink sm:text-3xl">{title}</h1>
        {subtitle ? <p className="mt-1 text-sm text-muted">{subtitle}</p> : null}
      </div>
      {actions ? <div className="flex flex-wrap gap-2">{actions}</div> : null}
    </div>
  )
}

export function Button({
  variant = 'primary',
  className = '',
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: 'primary' | 'secondary' | 'ghost' | 'danger' }) {
  const base =
    'inline-flex items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-sm font-600 transition disabled:cursor-not-allowed disabled:opacity-50'
  const styles = {
    primary: 'bg-forge-500 text-white hover:bg-forge-600 shadow-sm',
    secondary: 'bg-white text-ink border border-line hover:bg-forge-50',
    ghost: 'bg-transparent text-muted hover:bg-white hover:text-ink',
    danger: 'bg-forge-700 text-white hover:bg-forge-700/90',
  }
  return <button className={`${base} ${styles[variant]} ${className}`} {...props} />
}

export function Input({ className = '', ...props }: InputHTMLAttributes<HTMLInputElement>) {
  return (
    <input
      className={`w-full rounded-xl border border-line bg-white px-3.5 py-2.5 text-sm outline-none ring-forge-400/30 focus:ring-2 ${className}`}
      {...props}
    />
  )
}

export function Select({ className = '', children, ...props }: SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <select
      className={`w-full rounded-xl border border-line bg-white px-3.5 py-2.5 text-sm outline-none ring-forge-400/30 focus:ring-2 ${className}`}
      {...props}
    >
      {children}
    </select>
  )
}

export function TextArea({ className = '', ...props }: React.TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <textarea
      className={`w-full rounded-xl border border-line bg-white px-3.5 py-2.5 text-sm outline-none ring-forge-400/30 focus:ring-2 ${className}`}
      {...props}
    />
  )
}

export function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <label className="block space-y-1.5">
      <span className="text-xs font-600 uppercase tracking-wide text-muted">{label}</span>
      {children}
    </label>
  )
}

export function Panel({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <div className={`rounded-2xl border border-line bg-surface p-4 sm:p-5 ${className}`}>{children}</div>
}

export function EmptyState({ title, description }: { title: string; description: string }) {
  return (
    <div className="rounded-2xl border border-dashed border-line bg-white/60 px-4 py-10 text-center">
      <p className="font-display text-lg font-700 text-ink">{title}</p>
      <p className="mt-1 text-sm text-muted">{description}</p>
    </div>
  )
}

export function StatusBadge({ status }: { status: string }) {
  const map: Record<string, string> = {
    Pago: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    Pendente: 'bg-amber-50 text-amber-800 border-amber-200',
    Atrasado: 'bg-rose-50 text-rose-700 border-rose-200',
    Ativo: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    Inativo: 'bg-stone-100 text-stone-600 border-stone-200',
    Aprovado: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    'Em revisão': 'bg-amber-50 text-amber-800 border-amber-200',
  }
  return (
    <span className={`inline-flex rounded-lg border px-2 py-0.5 text-xs font-600 ${map[status] ?? 'bg-stone-50 text-stone-600 border-stone-200'}`}>
      {status}
    </span>
  )
}
