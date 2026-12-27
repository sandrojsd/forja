import { useEffect, useState } from 'react'
import { useAuth } from '../../auth/AuthContext'
import { branding } from '../../lib/branding'
import { ExerciseDetailModal, type ModalExercise } from '../../components/ExerciseDetailModal'
import { EmptyState, Panel } from '../../components/ui'
import { api } from '../../lib/api'
import type { WorkoutPlan } from '../../types'

export function TodayWorkoutPage() {
  const { user } = useAuth()
  const accent = branding(user).accent
  const [plan, setPlan] = useState<WorkoutPlan | null>(null)
  const [dayIndex, setDayIndex] = useState(0)
  const [active, setActive] = useState<ModalExercise | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    if (!user?.token) return
    setLoading(true)
    void api
      .myActiveWorkout(user.token)
      .then((data) => {
        setPlan(data)
        setDayIndex(0)
      })
      .catch((err) => setError(err instanceof Error ? err.message : 'Nenhum treino ativo'))
      .finally(() => setLoading(false))
  }, [user?.token])

  const day = plan?.days[dayIndex]

  return (
    <div className="space-y-4">
      <div>
        <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
          Portal do aluno
        </p>
        <h1 className="font-display text-2xl font-800 tracking-tight">Treino de hoje</h1>
        <p className="mt-1 text-sm text-muted">Abra um exercício para ver a execução e registrar séries.</p>
      </div>

      {loading ? <p className="text-sm text-muted">Carregando treino…</p> : null}
      {error && !plan ? <EmptyState title="Sem treino ativo" description={error} /> : null}

      {plan ? (
        <>
          <Panel>
            <h2 className="font-display text-xl font-800">{plan.title}</h2>
            {plan.description ? <p className="mt-1 text-sm text-muted">{plan.description}</p> : null}
            <div className="mt-4 flex flex-wrap gap-2">
              {plan.days.map((d, i) => (
                <button
                  key={d.id}
                  className={`rounded-full px-3 py-1.5 text-xs font-700 ${dayIndex === i ? 'text-white' : 'border border-line bg-white text-muted'}`}
                  style={dayIndex === i ? { background: accent } : undefined}
                  onClick={() => setDayIndex(i)}
                >
                  {d.name}
                </button>
              ))}
            </div>
          </Panel>

          <div className="space-y-3">
            {day?.exercises.map((ex) => (
              <button
                key={ex.id}
                className="flex w-full items-center gap-3 rounded-2xl border border-line bg-white p-4 text-left"
                onClick={() =>
                  setActive({
                    id: ex.id,
                    exerciseId: ex.exerciseId,
                    workoutExerciseId: ex.id,
                    name: ex.exerciseName,
                    muscleGroup: ex.muscleGroup,
                    subMuscle: ex.subMuscle,
                    instructions: ex.instructions,
                    tips: ex.tips,
                    videoUrl: ex.videoUrl,
                    videoStatus: ex.videoStatus,
                    loadHint: ex.loadHint,
                    sets: ex.sets,
                    reps: ex.reps,
                    restSeconds: ex.restSeconds,
                  })
                }
              >
                <div className="min-w-0 flex-1">
                  <p className="font-700 text-ink">{ex.exerciseName}</p>
                  <p className="text-xs text-muted">
                    {ex.sets}×{ex.reps}
                    {ex.loadHint ? ` · ${ex.loadHint}` : ''}
                    {ex.restSeconds ? ` · descanso ${ex.restSeconds}s` : ''}
                  </p>
                </div>
                <span className="rounded-full px-3 py-1 text-xs font-700 text-white" style={{ background: accent }}>
                  Abrir
                </span>
              </button>
            ))}
          </div>
        </>
      ) : null}

      {active && user?.token ? (
        <ExerciseDetailModal
          exercise={active}
          accent={accent}
          onClose={() => setActive(null)}
          onLog={async (payload) => {
            await api.logMySet(user.token, {
              exerciseId: active.exerciseId,
              workoutExerciseId: active.workoutExerciseId,
              ...payload,
            })
          }}
        />
      ) : null}
    </div>
  )
}
