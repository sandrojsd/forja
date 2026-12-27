import type { FormEvent } from 'react'
import { useEffect, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { StudentProgressDrawer } from '../components/StudentProgressDrawer'
import { WhatsAppInvite } from '../components/WhatsAppInvite'
import { Button, EmptyState, Field, Input, PageHeader, Panel, Select, StatusBadge, TextArea } from '../components/ui'
import { api } from '../lib/api'
import { formatBRL, formatDate } from '../lib/format'
import type { Student } from '../types'

const emptyForm = {
  fullName: '',
  email: '',
  whatsApp: '',
  birthDate: '',
  goal: '',
  healthNotes: '',
  planName: 'Mensal',
  monthlyFee: 250,
  paymentDueDay: 5,
  isActive: true,
}

export function StudentsPage() {
  const { user } = useAuth()
  const [students, setStudents] = useState<Student[]>([])
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState<'all' | 'active' | 'inactive'>('active')
  const [editing, setEditing] = useState<Student | null>(null)
  const [form, setForm] = useState(emptyForm)
  const [showForm, setShowForm] = useState(false)
  const [portal, setPortal] = useState<{ id: string; email: string; password: string } | null>(null)
  const [progressStudent, setProgressStudent] = useState<Student | null>(null)
  const [defaultFee, setDefaultFee] = useState<number | null>(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  const load = async () => {
    if (!user?.token) return
    const isActive = filter === 'all' ? null : filter === 'active'
    const data = await api.listStudents(user.token, search || undefined, isActive)
    setStudents(data)
  }

  useEffect(() => {
    void load().catch((err) => setError(err instanceof Error ? err.message : 'Erro ao listar alunos'))
  }, [user?.token, filter])

  useEffect(() => {
    if (!user?.token) return
    // Only prefills the create form, so a failure keeps the built-in fee.
    void api
      .getTenantSettings(user.token)
      .then((settings) => setDefaultFee(settings.defaultMonthlyFee ?? null))
      .catch(() => undefined)
  }, [user?.token])

  const openCreate = () => {
    setEditing(null)
    setForm({ ...emptyForm, monthlyFee: defaultFee ?? emptyForm.monthlyFee })
    setShowForm(true)
  }

  const openEdit = (student: Student) => {
    setEditing(student)
    setForm({
      fullName: student.fullName,
      email: student.email ?? '',
      whatsApp: student.whatsApp,
      birthDate: student.birthDate.slice(0, 10),
      goal: student.goal ?? '',
      healthNotes: student.healthNotes ?? '',
      planName: student.planName,
      monthlyFee: student.monthlyFee,
      paymentDueDay: student.paymentDueDay,
      isActive: student.isActive,
    })
    setShowForm(true)
  }

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    if (!user?.token) return
    setError('')
    try {
      const payload = {
        ...form,
        email: form.email || null,
        goal: form.goal || null,
        healthNotes: form.healthNotes || null,
      }
      if (editing) {
        await api.updateStudent(user.token, editing.id, payload)
        setMessage('Aluno atualizado.')
      } else {
        await api.createStudent(user.token, payload)
        setMessage('Aluno criado.')
      }
      setShowForm(false)
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao salvar aluno')
    }
  }

  return (
    <div>
      <PageHeader
        title="Alunos"
        subtitle="Cadastro, busca e acesso ao portal."
        actions={
          <>
            <Button variant="secondary" onClick={() => void load()}>
              Buscar
            </Button>
            <Button onClick={openCreate}>Novo aluno</Button>
          </>
        }
      />

      <div className="mb-4 grid gap-2 sm:grid-cols-[1fr_160px]">
        <Input
          placeholder="Buscar por nome"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          onKeyDown={(e) => e.key === 'Enter' && void load()}
        />
        <Select value={filter} onChange={(e) => setFilter(e.target.value as typeof filter)}>
          <option value="active">Ativos</option>
          <option value="inactive">Inativos</option>
          <option value="all">Todos</option>
        </Select>
      </div>

      {message ? <p className="mb-3 text-sm text-emerald-700">{message}</p> : null}
      {error ? <p className="mb-3 text-sm text-forge-700">{error}</p> : null}

      {showForm ? (
        <Panel className="mb-5">
          <h2 className="mb-4 font-display text-lg font-700">{editing ? 'Editar aluno' : 'Novo aluno'}</h2>
          <form className="grid gap-3 sm:grid-cols-2" onSubmit={onSubmit}>
            <Field label="Nome completo">
              <Input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
            </Field>
            <Field label="E-mail">
              <Input type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
            </Field>
            <Field label="WhatsApp">
              <Input value={form.whatsApp} onChange={(e) => setForm({ ...form, whatsApp: e.target.value })} required />
            </Field>
            <Field label="Nascimento">
              <Input type="date" value={form.birthDate} onChange={(e) => setForm({ ...form, birthDate: e.target.value })} required />
            </Field>
            <Field label="Objetivo">
              <Input value={form.goal} onChange={(e) => setForm({ ...form, goal: e.target.value })} />
            </Field>
            <Field label="Plano">
              <Input value={form.planName} onChange={(e) => setForm({ ...form, planName: e.target.value })} required />
            </Field>
            <Field label="Mensalidade (R$)">
              <Input
                type="number"
                step="0.01"
                value={form.monthlyFee}
                onChange={(e) => setForm({ ...form, monthlyFee: Number(e.target.value) })}
                required
              />
            </Field>
            <Field label="Dia do vencimento (1–28)">
              <Input
                type="number"
                min={1}
                max={28}
                value={form.paymentDueDay}
                onChange={(e) => setForm({ ...form, paymentDueDay: Number(e.target.value) })}
                required
              />
            </Field>
            <div className="sm:col-span-2">
              <Field label="Observações de saúde">
                <TextArea rows={3} value={form.healthNotes} onChange={(e) => setForm({ ...form, healthNotes: e.target.value })} />
              </Field>
            </div>
            {editing ? (
              <Field label="Status">
                <Select
                  value={form.isActive ? 'true' : 'false'}
                  onChange={(e) => setForm({ ...form, isActive: e.target.value === 'true' })}
                >
                  <option value="true">Ativo</option>
                  <option value="false">Inativo</option>
                </Select>
              </Field>
            ) : null}
            <div className="flex gap-2 sm:col-span-2">
              <Button type="submit">Salvar</Button>
              <Button type="button" variant="ghost" onClick={() => setShowForm(false)}>
                Cancelar
              </Button>
            </div>
          </form>
        </Panel>
      ) : null}

      {portal ? (
        <Panel className="mb-5">
          <h2 className="mb-3 font-display text-lg font-700">Portal do aluno</h2>
          <form
            className="grid gap-3 sm:grid-cols-2"
            onSubmit={async (e) => {
              e.preventDefault()
              if (!user?.token) return
              try {
                const res = await api.provisionLogin(user.token, portal.id, portal.email, portal.password)
                setMessage(res.message)
                setPortal(null)
                await load()
              } catch (err) {
                setError(err instanceof Error ? err.message : 'Erro ao provisionar login')
              }
            }}
          >
            <Field label="E-mail de acesso">
              <Input
                type="email"
                value={portal.email}
                onChange={(e) => setPortal({ ...portal, email: e.target.value })}
                required
              />
            </Field>
            <Field label="Nova senha">
              <Input
                type="password"
                value={portal.password}
                onChange={(e) => setPortal({ ...portal, password: e.target.value })}
                required
                minLength={6}
              />
            </Field>
            <div className="flex gap-2 sm:col-span-2">
              <Button type="submit">Salvar credenciais</Button>
              <Button type="button" variant="ghost" onClick={() => setPortal(null)}>
                Cancelar
              </Button>
            </div>
          </form>
        </Panel>
      ) : null}

      {students.length === 0 ? (
        <EmptyState title="Nenhum aluno" description="Cadastre o primeiro aluno para começar." />
      ) : (
        <div className="space-y-3">
          {students.map((student) => (
            <Panel key={student.id}>
              <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <h3 className="font-display text-lg font-700">{student.fullName}</h3>
                    <StatusBadge status={student.isActive ? 'Ativo' : 'Inativo'} />
                    {student.hasPortalAccess ? <StatusBadge status="Portal" /> : null}
                  </div>
                  <p className="mt-1 text-sm text-muted">
                    {student.planName} · {formatBRL(student.monthlyFee)} · vence dia {student.paymentDueDay}
                  </p>
                  <p className="text-sm text-muted">
                    WhatsApp {student.whatsApp} · Nasc. {formatDate(student.birthDate)}
                  </p>
                  {student.goal ? <p className="mt-1 text-sm">Objetivo: {student.goal}</p> : null}
                  {student.isActive && student.hasPortalAccess && student.email ? (
                    <div className="mt-3">
                      <WhatsAppInvite student={student} />
                    </div>
                  ) : null}
                </div>
                <div className="flex flex-wrap gap-2">
                  <Button variant="secondary" onClick={() => setProgressStudent(student)}>
                    Progresso
                  </Button>
                  <Button variant="secondary" onClick={() => openEdit(student)}>
                    Editar
                  </Button>
                  <Button
                    variant="secondary"
                    onClick={() =>
                      setPortal({ id: student.id, email: student.email ?? '', password: '' })
                    }
                  >
                    Portal
                  </Button>
                  {student.isActive ? (
                    <Button
                      variant="ghost"
                      onClick={async () => {
                        if (!user?.token) return
                        await api.deactivateStudent(user.token, student.id)
                        setMessage('Aluno desativado.')
                        await load()
                      }}
                    >
                      Desativar
                    </Button>
                  ) : null}
                </div>
              </div>
            </Panel>
          ))}
        </div>
      )}

      {progressStudent ? (
        <StudentProgressDrawer student={progressStudent} onClose={() => setProgressStudent(null)} />
      ) : null}
    </div>
  )
}
