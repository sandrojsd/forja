import { useEffect, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { Button, EmptyState, Field, PageHeader, Panel, Select, StatusBadge } from '../components/ui'
import { api } from '../lib/api'
import { formatBRL, formatDate, monthName, paymentMethodLabel } from '../lib/format'
import type { Payment, PaymentMethod, PaymentStatus, PaymentSummary } from '../types'

export function PaymentsPage() {
  const { user } = useAuth()
  const now = new Date()
  const [year, setYear] = useState(now.getFullYear())
  const [month, setMonth] = useState(now.getMonth() + 1)
  const [status, setStatus] = useState<PaymentStatus | ''>('')
  const [payments, setPayments] = useState<Payment[]>([])
  const [summary, setSummary] = useState<PaymentSummary | null>(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [payingId, setPayingId] = useState<string | null>(null)
  const [method, setMethod] = useState<PaymentMethod>('Pix')

  const load = async () => {
    if (!user?.token) return
    const [list, sum] = await Promise.all([
      api.listPayments(user.token, year, month, status),
      api.paymentSummary(user.token, year, month),
    ])
    setPayments(list)
    setSummary(sum)
  }

  useEffect(() => {
    void load().catch((err) => setError(err instanceof Error ? err.message : 'Erro ao carregar pagamentos'))
  }, [user?.token, year, month, status])

  return (
    <div>
      <PageHeader
        title="Pagamentos"
        subtitle="Mensalidades, geração e cobrança via WhatsApp."
        actions={
          <Button
            onClick={async () => {
              if (!user?.token) return
              try {
                const res = await api.generatePayments(user.token, year, month)
                setMessage(`Gerados: ${res.created} · já existentes: ${res.skipped}`)
                await load()
              } catch (err) {
                setError(err instanceof Error ? err.message : 'Erro ao gerar cobranças')
              }
            }}
          >
            Gerar mensalidades
          </Button>
        }
      />

      <div className="mb-4 grid gap-2 sm:grid-cols-3">
        <Field label="Mês">
          <Select value={month} onChange={(e) => setMonth(Number(e.target.value))}>
            {Array.from({ length: 12 }, (_, i) => i + 1).map((m) => (
              <option key={m} value={m}>
                {monthName(m)}
              </option>
            ))}
          </Select>
        </Field>
        <Field label="Ano">
          <Select value={year} onChange={(e) => setYear(Number(e.target.value))}>
            {[year - 1, year, year + 1].map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </Select>
        </Field>
        <Field label="Status">
          <Select value={status} onChange={(e) => setStatus(e.target.value as PaymentStatus | '')}>
            <option value="">Todos</option>
            <option value="Pendente">Pendente</option>
            <option value="Pago">Pago</option>
            <option value="Atrasado">Atrasado</option>
          </Select>
        </Field>
      </div>

      <div className="mb-5 grid gap-3 sm:grid-cols-4">
        <MiniKpi label="Total" value={summary ? formatBRL(summary.total) : '—'} />
        <MiniKpi label="Recebido" value={summary ? formatBRL(summary.recebido) : '—'} />
        <MiniKpi label="A receber" value={summary ? formatBRL(summary.aReceber) : '—'} />
        <MiniKpi label="Atrasado" value={summary ? formatBRL(summary.atrasado) : '—'} />
      </div>

      {message ? <p className="mb-3 text-sm text-emerald-700">{message}</p> : null}
      {error ? <p className="mb-3 text-sm text-forge-700">{error}</p> : null}

      {payments.length === 0 ? (
        <EmptyState
          title="Sem cobranças neste mês"
          description="Use “Gerar mensalidades” para criar as cobranças dos alunos ativos."
        />
      ) : (
        <div className="space-y-3">
          {payments.map((payment) => (
            <Panel key={payment.id}>
              <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <h3 className="font-display text-lg font-700">{payment.studentName}</h3>
                    <StatusBadge status={payment.status} />
                  </div>
                  <p className="mt-1 text-sm text-muted">
                    {formatBRL(payment.amount)} · venc. {formatDate(payment.dueDate)}
                    {payment.paymentMethod ? ` · ${paymentMethodLabel(payment.paymentMethod)}` : ''}
                  </p>
                </div>
                <div className="flex flex-wrap gap-2">
                  {payment.status !== 'Pago' ? (
                    <>
                      {payingId === payment.id ? (
                        <>
                          <Select
                            className="!w-auto"
                            value={method}
                            onChange={(e) => setMethod(e.target.value as PaymentMethod)}
                          >
                            <option value="Pix">Pix</option>
                            <option value="Cartao">Cartão</option>
                            <option value="Dinheiro">Dinheiro</option>
                            <option value="Transferencia">Transferência</option>
                          </Select>
                          <Button
                            onClick={async () => {
                              if (!user?.token) return
                              await api.markPaid(user.token, payment.id, method)
                              setPayingId(null)
                              setMessage(`Pagamento de ${payment.studentName} confirmado.`)
                              await load()
                            }}
                          >
                            Confirmar
                          </Button>
                        </>
                      ) : (
                        <Button variant="secondary" onClick={() => setPayingId(payment.id)}>
                          Marcar como pago
                        </Button>
                      )}
                      <a href={payment.whatsAppReminderUrl} target="_blank" rel="noreferrer">
                        <Button type="button" variant="ghost">
                          Lembrar no WhatsApp
                        </Button>
                      </a>
                    </>
                  ) : null}
                </div>
              </div>
            </Panel>
          ))}
        </div>
      )}
    </div>
  )
}

function MiniKpi({ label, value }: { label: string; value: string }) {
  return (
    <Panel className="!py-3">
      <p className="text-xs font-600 uppercase tracking-wide text-muted">{label}</p>
      <p className="mt-1 font-display text-lg font-700">{value}</p>
    </Panel>
  )
}
