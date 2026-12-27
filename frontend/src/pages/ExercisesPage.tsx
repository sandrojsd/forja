import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { Button, EmptyState, Field, Input, PageHeader, Panel, Select, StatusBadge, TextArea } from '../components/ui'
import { api } from '../lib/api'
import { MUSCLE_GROUPS, SUB_MUSCLES, type BodySide, type Exercise, type VideoStatus } from '../types'

const videoLabel: Record<VideoStatus, string> = {
  Pending: 'Sem vídeo',
  InReview: 'Em revisão',
  Approved: 'Aprovado',
}

export function ExercisesPage() {
  const { user } = useAuth()
  const [items, setItems] = useState<Exercise[]>([])
  const [muscleGroup, setMuscleGroup] = useState('')
  const [bodySide, setBodySide] = useState<BodySide | ''>('')
  const [search, setSearch] = useState('')
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [loading, setLoading] = useState(true)
  const [showForm, setShowForm] = useState(false)
  const [form, setForm] = useState({
    name: '',
    muscleGroup: 'Peito',
    subMuscle: '',
    bodySide: 'Front' as BodySide,
    instructions: '',
    tips: '',
    defaultLoadHint: '',
  })

  const load = async () => {
    if (!user?.token) return
    setLoading(true)
    setError('')
    try {
      const data = await api.listExercises(user.token, {
        muscleGroup: muscleGroup || undefined,
        bodySide: bodySide || undefined,
        search: search || undefined,
      })
      setItems(data)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao carregar exercícios')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void load()
  }, [user?.token, muscleGroup, bodySide])

  const create = async () => {
    if (!user?.token) return
    setError('')
    setMessage('')
    try {
      await api.createExercise(user.token, {
        name: form.name,
        muscleGroup: form.muscleGroup,
        subMuscle: form.subMuscle || null,
        bodySide: form.bodySide,
        instructions: form.instructions || null,
        tips: form.tips || null,
        defaultLoadHint: form.defaultLoadHint || null,
        videoStatus: 'Pending',
      })
      setShowForm(false)
      setForm({ name: '', muscleGroup: 'Peito', subMuscle: '', bodySide: 'Front', instructions: '', tips: '', defaultLoadHint: '' })
      setMessage('Exercício customizado criado.')
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao criar')
    }
  }

  const remove = async (exercise: Exercise) => {
    if (!user?.token || exercise.isGlobal) return
    if (!confirm(`Excluir exercício "${exercise.name}"?`)) return
    try {
      await api.deleteExercise(user.token, exercise.id)
      setMessage('Exercício removido.')
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao excluir')
    }
  }

  return (
    <div>
      <PageHeader
        title="Exercícios"
        subtitle="Catálogo global compartilhado e exercícios customizados do seu studio."
        actions={
          <div className="flex flex-wrap gap-2">
            <Link
              to="/app/videos"
              className="inline-flex items-center justify-center rounded-xl border border-line bg-white px-4 py-2.5 text-sm font-600 hover:bg-forge-50"
            >
              Vídeos dos Exercícios
            </Link>
            <Button onClick={() => setShowForm((v) => !v)}>{showForm ? 'Fechar' : 'Novo exercício'}</Button>
          </div>
        }
      />

      <Panel className="mb-4">
        <div className="grid gap-3 sm:grid-cols-4">
          <Field label="Busca">
            <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Nome ou submúsculo" />
          </Field>
          <Field label="Grupo muscular">
            <Select value={muscleGroup} onChange={(e) => setMuscleGroup(e.target.value)}>
              <option value="">Todos</option>
              {MUSCLE_GROUPS.map((g) => (
                <option key={g} value={g}>
                  {g}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Lado do corpo">
            <Select value={bodySide} onChange={(e) => setBodySide(e.target.value as BodySide | '')}>
              <option value="">Todos</option>
              <option value="Front">Frente</option>
              <option value="Back">Costas</option>
            </Select>
          </Field>
          <div className="flex items-end">
            <Button variant="secondary" className="w-full" onClick={() => void load()}>
              Filtrar
            </Button>
          </div>
        </div>
      </Panel>

      {showForm ? (
        <Panel className="mb-4 space-y-3">
          <h2 className="font-display text-lg font-700">Novo exercício customizado</h2>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Nome">
              <Input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
            </Field>
            <Field label="Grupo">
              <Select
                value={form.muscleGroup}
                onChange={(e) => setForm({ ...form, muscleGroup: e.target.value, subMuscle: '' })}
              >
                {MUSCLE_GROUPS.map((g) => (
                  <option key={g} value={g}>
                    {g}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Submúsculo">
              <Select value={form.subMuscle} onChange={(e) => setForm({ ...form, subMuscle: e.target.value })}>
                <option value="">—</option>
                {(SUB_MUSCLES[form.muscleGroup] ?? []).map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Lado">
              <Select
                value={form.bodySide}
                onChange={(e) => setForm({ ...form, bodySide: e.target.value as BodySide })}
              >
                <option value="Front">Frente</option>
                <option value="Back">Costas</option>
              </Select>
            </Field>
            <Field label="Como executar">
              <TextArea rows={3} value={form.instructions} onChange={(e) => setForm({ ...form, instructions: e.target.value })} />
            </Field>
            <Field label="Dicas">
              <TextArea rows={3} value={form.tips} onChange={(e) => setForm({ ...form, tips: e.target.value })} />
            </Field>
            <Field label="Dica de carga">
              <Input value={form.defaultLoadHint} onChange={(e) => setForm({ ...form, defaultLoadHint: e.target.value })} />
            </Field>
          </div>
          <Button onClick={() => void create()}>Salvar exercício</Button>
        </Panel>
      ) : null}

      {error ? <p className="mb-3 text-sm text-forge-700">{error}</p> : null}
      {message ? <p className="mb-3 text-sm text-emerald-700">{message}</p> : null}

      {loading ? <p className="text-sm text-muted">Carregando…</p> : null}
      {!loading && items.length === 0 ? (
        <EmptyState title="Nenhum exercício" description="Ajuste os filtros ou cadastre um exercício customizado." />
      ) : null}

      <div className="space-y-3">
        {items.map((exercise) => (
          <Panel key={exercise.id} className="space-y-2">
            <div className="flex flex-wrap items-start justify-between gap-2">
              <div>
                <h3 className="font-display text-lg font-700">{exercise.name}</h3>
                <p className="text-sm text-muted">
                  {exercise.muscleGroup}
                  {exercise.subMuscle ? ` · ${exercise.subMuscle}` : ''} · {exercise.bodySide === 'Front' ? 'Frente' : 'Costas'}
                  {exercise.isGlobal ? ' · Global' : ' · Custom'}
                </p>
              </div>
              <div className="flex items-center gap-2">
                <StatusBadge status={videoLabel[exercise.videoStatus]} />
                {!exercise.isGlobal ? (
                  <Button variant="danger" onClick={() => void remove(exercise)}>
                    Excluir
                  </Button>
                ) : null}
              </div>
            </div>
            {exercise.instructions ? <p className="text-sm text-muted line-clamp-2">{exercise.instructions}</p> : null}
          </Panel>
        ))}
      </div>
    </div>
  )
}
