import { useEffect, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { Button, EmptyState, PageHeader, Panel } from '../components/ui'
import { api } from '../lib/api'
import { formatBRL } from '../lib/format'
import type { BirthdayStudent, BirthdaysResponse, DashboardSummary } from '../types'

export function DashboardPage() {
  const { user } = useAuth()
  const [summary, setSummary] = useState<DashboardSummary | null>(null)
  const [birthdays, setBirthdays] = useState<BirthdaysResponse | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!user?.token) return
    const load = async () => {
      try {
        const [s, b] = await Promise.all([api.dashboardSummary(user.token), api.birthdays(user.token)])
        setSummary(s)
        setBirthdays(b)
      } catch (err) {
        setError(err instanceof Error ? err.message : 'Erro ao carregar dashboard')
      }
    }
    void load()
  }, [user?.token])

  return (
    <div>
      <PageHeader
        title="Dashboard"
        subtitle={`Olá, ${user?.fullName?.split(' ')[0]} — visão do mês atual.`}
      />

      {error ? <p className="mb-4 text-sm text-forge-700">{error}</p> : null}

      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <Kpi label="Alunos ativos" value={summary ? String(summary.activeStudents) : '—'} />
        <Kpi label="Recebido" value={summary ? formatBRL(summary.recebido) : '—'} tone="ok" />
        <Kpi label="A receber" value={summary ? formatBRL(summary.aReceber) : '—'} tone="warn" />
        <Kpi label="Atrasado" value={summary ? formatBRL(summary.atrasado) : '—'} tone="bad" />
      </div>

      <div className="mt-6">
        <h2 className="font-display text-xl font-700">Aniversariantes</h2>
        <p className="mt-1 text-sm text-muted">
          Hoje {summary?.birthdaysToday ?? 0} · próximos 7 dias {summary?.birthdaysNext7Days ?? 0} · este mês{' '}
          {summary?.birthdaysThisMonth ?? 0}
        </p>
      </div>

      <div className="mt-4 grid gap-4 lg:grid-cols-3">
        <BirthdayGroup title="Hoje" items={birthdays?.today ?? []} />
        <BirthdayGroup title="Próximos 7 dias" items={birthdays?.next7Days ?? []} />
        <BirthdayGroup title="Este mês" items={birthdays?.thisMonth ?? []} />
      </div>
    </div>
  )
}

function Kpi({ label, value, tone }: { label: string; value: string; tone?: 'ok' | 'warn' | 'bad' }) {
  const color =
    tone === 'ok' ? 'text-emerald-700' : tone === 'warn' ? 'text-amber-700' : tone === 'bad' ? 'text-rose-700' : 'text-ink'
  return (
    <Panel>
      <p className="text-xs font-600 uppercase tracking-wide text-muted">{label}</p>
      <p className={`mt-2 font-display text-2xl font-800 ${color}`}>{value}</p>
    </Panel>
  )
}

function BirthdayGroup({ title, items }: { title: string; items: BirthdayStudent[] }) {
  return (
    <Panel>
      <h3 className="font-display text-base font-700">{title}</h3>
      {items.length === 0 ? (
        <div className="mt-3">
          <EmptyState title="Nenhum aniversário" description="Nada por aqui neste período." />
        </div>
      ) : (
        <ul className="mt-3 space-y-3">
          {items.map((item) => (
            <li key={`${title}-${item.id}`} className="flex items-center justify-between gap-2">
              <div>
                <p className="text-sm font-600">{item.fullName}</p>
                <p className="text-xs text-muted">
                  {item.daysUntil === 0 ? 'Hoje' : `em ${item.daysUntil} dia(s)`}
                </p>
              </div>
              <a href={item.whatsAppUrl} target="_blank" rel="noreferrer">
                <Button type="button" variant="secondary" className="!px-3 !py-2 text-xs">
                  WhatsApp
                </Button>
              </a>
            </li>
          ))}
        </ul>
      )}
    </Panel>
  )
}
