import { useEffect, useMemo, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { Button, EmptyState, Field, Input, PageHeader, Panel, Select, StatusBadge, TextArea } from '../components/ui'
import { api } from '../lib/api'
import type { Exercise, Student, UpsertWorkoutPlanPayload, WorkoutPlan, WorkoutPlanSummary } from '../types'

type DayDraft = UpsertWorkoutPlanPayload['days'][number]

const emptyDay = (order: number): DayDraft => ({
  name: `Treino ${String.fromCharCode(64 + order)}`,
  order,
  dayOfWeek: null,
  exercises: [],
})

export function WorkoutsPage() {
  const { user } = useAuth()
  const [plans, setPlans] = useState<WorkoutPlanSummary[]>([])
  const [students, setStudents] = useState<Student[]>([])
  const [exercises, setExercises] = useState<Exercise[]>([])
  const [editingId, setEditingId] = useState<string | null>(null)
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [studentId, setStudentId] = useState('')
  const [isActive, setIsActive] = useState(true)
  const [days, setDays] = useState<DayDraft[]>([emptyDay(1)])
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [showEditor, setShowEditor] = useState(false)
  const [loading, setLoading] = useState(true)

  const exerciseMap = useMemo(() => new Map(exercises.map((e) => [e.id, e])), [exercises])

  const load = async () => {
    if (!user?.token) return
    setLoading(true)
    try {
      const [planList, studentList, exerciseList] = await Promise.all([
        api.listWorkoutPlans(user.token),
        api.listStudents(user.token, undefined, true),
        api.listExercises(user.token),
      ])
      setPlans(planList)
      setStudents(studentList)
      setExercises(exerciseList)
      if (!studentId && studentList[0]) setStudentId(studentList[0].id)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao carregar treinos')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void load()
  }, [user?.token])

  const resetEditor = () => {
    setEditingId(null)
    setTitle('')
    setDescription('')
    setIsActive(true)
    setDays([emptyDay(1)])
    setStudentId(students[0]?.id ?? '')
  }

  const openCreate = () => {
    resetEditor()
    setShowEditor(true)
  }

  const openEdit = async (id: string) => {
    if (!user?.token) return
    setError('')
    try {
      const plan = await api.getWorkoutPlan(user.token, id)
      fillFromPlan(plan)
      setShowEditor(true)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao abrir treino')
    }
  }

  const fillFromPlan = (plan: WorkoutPlan) => {
    setEditingId(plan.id)
    setTitle(plan.title)
    setDescription(plan.description ?? '')
    setStudentId(plan.studentId)
    setIsActive(plan.isActive)
    setDays(
      plan.days.map((d) => ({
        name: d.name,
        order: d.order,
        dayOfWeek: d.dayOfWeek ?? null,
        exercises: d.exercises.map((e) => ({
          exerciseId: e.exerciseId,
          order: e.order,
          sets: e.sets,
          reps: e.reps,
          loadHint: e.loadHint,
          restSeconds: e.restSeconds,
          notes: e.notes,
        })),
      })),
    )
  }

  const save = async () => {
    if (!user?.token) return
    setError('')
    setMessage('')
    const payload: UpsertWorkoutPlanPayload = {
      studentId,
      title,
      description: description || null,
      isActive,
      days,
    }
    try {
      if (editingId) {
        await api.updateWorkoutPlan(user.token, editingId, payload)
        setMessage('Treino atualizado.')
      } else {
        await api.createWorkoutPlan(user.token, payload)
        setMessage('Treino criado.')
      }
      setShowEditor(false)
      resetEditor()
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao salvar treino')
    }
  }

  const remove = async (id: string) => {
    if (!user?.token) return
    if (!confirm('Excluir este plano de treino?')) return
    try {
      await api.deleteWorkoutPlan(user.token, id)
      setMessage('Treino excluído.')
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao excluir')
    }
  }

  const updateDay = (index: number, patch: Partial<DayDraft>) => {
    setDays((prev) => prev.map((d, i) => (i === index ? { ...d, ...patch } : d)))
  }

  const addExerciseToDay = (dayIndex: number, exerciseId: string) => {
    if (!exerciseId) return
    const exercise = exerciseMap.get(exerciseId)
    setDays((prev) =>
      prev.map((d, i) => {
        if (i !== dayIndex) return d
        return {
          ...d,
          exercises: [
            ...d.exercises,
            {
              exerciseId,
              order: d.exercises.length + 1,
              sets: 3,
              reps: '12',
              loadHint: exercise?.defaultLoadHint ?? null,
              restSeconds: 60,
              notes: null,
            },
          ],
        }
      }),
    )
  }

  return (
    <div>
      <PageHeader
        title="Treinos"
        subtitle="Monte planos com dias e exercícios e atribua aos alunos."
        actions={<Button onClick={openCreate}>Novo treino</Button>}
      />

      {error ? <p className="mb-3 text-sm text-forge-700">{error}</p> : null}
      {message ? <p className="mb-3 text-sm text-emerald-700">{message}</p> : null}

      {showEditor ? (
        <Panel className="mb-5 space-y-4">
          <div className="flex items-center justify-between gap-2">
            <h2 className="font-display text-lg font-700">{editingId ? 'Editar treino' : 'Novo treino'}</h2>
            <Button variant="ghost" onClick={() => setShowEditor(false)}>
              Fechar
            </Button>
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Título">
              <Input value={title} onChange={(e) => setTitle(e.target.value)} />
            </Field>
            <Field label="Aluno">
              <Select value={studentId} onChange={(e) => setStudentId(e.target.value)}>
                {students.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.fullName}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Descrição">
              <TextArea rows={2} value={description} onChange={(e) => setDescription(e.target.value)} />
            </Field>
            <Field label="Status">
              <Select value={isActive ? '1' : '0'} onChange={(e) => setIsActive(e.target.value === '1')}>
                <option value="1">Ativo</option>
                <option value="0">Inativo</option>
              </Select>
            </Field>
          </div>

          {days.map((day, dayIndex) => (
            <div key={dayIndex} className="rounded-2xl border border-line bg-canvas/60 p-4 space-y-3">
              <div className="grid gap-3 sm:grid-cols-[1fr_auto]">
                <Field label="Nome do dia">
                  <Input value={day.name} onChange={(e) => updateDay(dayIndex, { name: e.target.value })} />
                </Field>
                <div className="flex items-end">
                  <Button
                    variant="danger"
                    disabled={days.length <= 1}
                    onClick={() => setDays((prev) => prev.filter((_, i) => i !== dayIndex).map((d, i) => ({ ...d, order: i + 1 })))}
                  >
                    Remover dia
                  </Button>
                </div>
              </div>

              <div className="space-y-2">
                {day.exercises.map((ex, exIndex) => (
                  <div key={exIndex} className="grid gap-2 rounded-xl border border-line bg-white p-3 sm:grid-cols-6">
                    <div className="sm:col-span-2">
                      <p className="text-sm font-600">{exerciseMap.get(ex.exerciseId)?.name ?? 'Exercício'}</p>
                      <p className="text-xs text-muted">{exerciseMap.get(ex.exerciseId)?.muscleGroup}</p>
                    </div>
                    <Field label="Séries">
                      <Input
                        type="number"
                        value={ex.sets}
                        onChange={(e) => {
                          const sets = Number(e.target.value)
                          setDays((prev) =>
                            prev.map((d, i) =>
                              i === dayIndex
                                ? {
                                    ...d,
                                    exercises: d.exercises.map((item, j) => (j === exIndex ? { ...item, sets } : item)),
                                  }
                                : d,
                            ),
                          )
                        }}
                      />
                    </Field>
                    <Field label="Reps">
                      <Input
                        value={ex.reps}
                        onChange={(e) => {
                          const reps = e.target.value
                          setDays((prev) =>
                            prev.map((d, i) =>
                              i === dayIndex
                                ? {
                                    ...d,
                                    exercises: d.exercises.map((item, j) => (j === exIndex ? { ...item, reps } : item)),
                                  }
                                : d,
                            ),
                          )
                        }}
                      />
                    </Field>
                    <Field label="Carga">
                      <Input
                        value={ex.loadHint ?? ''}
                        onChange={(e) => {
                          const loadHint = e.target.value
                          setDays((prev) =>
                            prev.map((d, i) =>
                              i === dayIndex
                                ? {
                                    ...d,
                                    exercises: d.exercises.map((item, j) =>
                                      j === exIndex ? { ...item, loadHint } : item,
                                    ),
                                  }
                                : d,
                            ),
                          )
                        }}
                      />
                    </Field>
                    <div className="flex items-end">
                      <Button
                        variant="ghost"
                        onClick={() =>
                          setDays((prev) =>
                            prev.map((d, i) =>
                              i === dayIndex
                                ? {
                                    ...d,
                                    exercises: d.exercises
                                      .filter((_, j) => j !== exIndex)
                                      .map((item, j) => ({ ...item, order: j + 1 })),
                                  }
                                : d,
                            ),
                          )
                        }
                      >
                        Remover
                      </Button>
                    </div>
                  </div>
                ))}
              </div>

              <Field label="Adicionar exercício da biblioteca">
                <Select defaultValue="" onChange={(e) => {
                  addExerciseToDay(dayIndex, e.target.value)
                  e.target.value = ''
                }}>
                  <option value="">Selecione…</option>
                  {exercises.map((e) => (
                    <option key={e.id} value={e.id}>
                      {e.name} ({e.muscleGroup})
                    </option>
                  ))}
                </Select>
              </Field>
            </div>
          ))}

          <div className="flex flex-wrap gap-2">
            <Button variant="secondary" onClick={() => setDays((prev) => [...prev, emptyDay(prev.length + 1)])}>
              Adicionar dia
            </Button>
            <Button onClick={() => void save()}>Salvar treino</Button>
          </div>
        </Panel>
      ) : null}

      {loading ? <p className="text-sm text-muted">Carregando…</p> : null}
      {!loading && plans.length === 0 ? (
        <EmptyState title="Nenhum treino" description="Crie o primeiro plano e atribua a um aluno." />
      ) : null}

      <div className="space-y-3">
        {plans.map((plan) => (
          <Panel key={plan.id} className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="font-display text-lg font-700">{plan.title}</h3>
                <StatusBadge status={plan.isActive ? 'Ativo' : 'Inativo'} />
              </div>
              <p className="text-sm text-muted">
                {plan.studentName} · {plan.dayCount} dias · {plan.exerciseCount} exercícios
              </p>
              {plan.description ? <p className="mt-1 text-sm text-muted">{plan.description}</p> : null}
            </div>
            <div className="flex gap-2">
              <Button variant="secondary" onClick={() => void openEdit(plan.id)}>
                Editar
              </Button>
              <Button variant="danger" onClick={() => void remove(plan.id)}>
                Excluir
              </Button>
            </div>
          </Panel>
        ))}
      </div>
    </div>
  )
}
