import { useEffect, useMemo, useState } from 'react'
import { useAuth } from '../../auth/AuthContext'
import { branding } from '../../lib/branding'
import { BodyMapSvg } from '../../components/BodyMapSvg'
import { ExerciseDetailModal, type ModalExercise } from '../../components/ExerciseDetailModal'
import { EmptyState, Panel } from '../../components/ui'
import { api } from '../../lib/api'
import { SUB_MUSCLES, type BodySide, type Exercise } from '../../types'

/** Grupos que aparecem nas duas vistas — filtramos só por muscleGroup (não por bodySide). */
const SHARED_GROUPS = new Set(['Ombros', 'Panturrilhas'])

export function MuscleMapPage() {
  const { user } = useAuth()
  const accent = branding(user).accent
  const [side, setSide] = useState<BodySide>('Front')
  const [selected, setSelected] = useState<string | null>('Peito')
  const [subFilter, setSubFilter] = useState('Todas')
  const [exercises, setExercises] = useState<Exercise[]>([])
  const [active, setActive] = useState<ModalExercise | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    if (!user?.token) return
    setLoading(true)
    void api
      .listExercises(user.token)
      .then(setExercises)
      .catch((err) => setError(err instanceof Error ? err.message : 'Erro ao carregar'))
      .finally(() => setLoading(false))
  }, [user?.token])

  useEffect(() => {
    setSubFilter('Todas')
  }, [selected])

  const filtered = useMemo(() => {
    return exercises.filter((e) => {
      if (selected && e.muscleGroup !== selected) return false
      if (selected && !SHARED_GROUPS.has(selected) && e.bodySide !== side) return false
      if (subFilter !== 'Todas' && e.subMuscle !== subFilter) return false
      return true
    })
  }, [exercises, selected, subFilter, side])

  const chips = selected ? ['Todas', ...(SUB_MUSCLES[selected] ?? [])] : ['Todas']

  return (
    <div className="space-y-4">
      <div>
        <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
          Portal do aluno
        </p>
        <h1 className="font-display text-2xl font-800 tracking-tight">Mapa muscular</h1>
        <p className="mt-1 text-sm text-muted">Toque em um grupo muscular para ver os exercícios.</p>
      </div>

      <div className="flex gap-2">
        {([
          ['Front', 'Frente'],
          ['Back', 'Costas'],
        ] as const).map(([value, label]) => (
          <button
            key={value}
            className={`rounded-full px-4 py-2 text-sm font-700 transition ${side === value ? 'text-white' : 'bg-white text-muted border border-line'}`}
            style={side === value ? { background: accent } : undefined}
            onClick={() => {
              setSide(value)
              setSelected(value === 'Front' ? 'Peito' : 'Costas')
            }}
          >
            {label}
          </button>
        ))}
      </div>

      {error ? <p className="text-sm text-forge-700">{error}</p> : null}

      <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.1fr)]">
        <div className="space-y-3">
          <Panel className="overflow-hidden">
            <BodyMapSvg
              side={side}
              selected={selected}
              accent={accent}
              onSelect={(group) => setSelected(group)}
            />
          </Panel>

          {selected ? (
            <div className="rounded-2xl border border-line bg-white p-4 shadow-sm">
              <p className="font-display text-lg font-800" style={{ color: accent }}>
                {selected}
              </p>
              <div className="mt-2 flex flex-wrap gap-1.5">
                {chips.map((chip) => (
                  <button
                    key={chip}
                    className={`rounded-full px-2.5 py-1 text-[11px] font-700 ${subFilter === chip ? 'text-white' : 'bg-canvas text-muted'}`}
                    style={subFilter === chip ? { background: accent } : undefined}
                    onClick={() => setSubFilter(chip)}
                  >
                    {chip}
                  </button>
                ))}
              </div>
            </div>
          ) : null}
        </div>

        <div className="space-y-3">
          {loading ? <p className="text-sm text-muted">Carregando exercícios…</p> : null}
          {!loading && filtered.length === 0 ? (
            <EmptyState title="Sem exercícios" description="Nenhum exercício para este filtro." />
          ) : null}
          {filtered.map((exercise) => (
            <button
              key={exercise.id}
              className="flex w-full items-center gap-3 rounded-2xl border border-line bg-white p-3 text-left transition hover:border-forge-300"
              onClick={() =>
                setActive({
                  id: exercise.id,
                  exerciseId: exercise.id,
                  name: exercise.name,
                  muscleGroup: exercise.muscleGroup,
                  subMuscle: exercise.subMuscle,
                  instructions: exercise.instructions,
                  tips: exercise.tips,
                  videoUrl: exercise.videoUrl,
                  videoStatus: exercise.videoStatus,
                  loadHint: exercise.defaultLoadHint,
                })
              }
            >
              <div
                className="flex h-14 w-14 shrink-0 items-center justify-center rounded-xl text-xs font-700 text-white"
                style={{ background: `${accent}` }}
              >
                {exercise.muscleGroup.slice(0, 3)}
              </div>
              <div className="min-w-0 flex-1">
                <p className="truncate font-700 text-ink">{exercise.name}</p>
                <p className="truncate text-xs text-muted">
                  {exercise.subMuscle || exercise.muscleGroup}
                  {exercise.defaultLoadHint ? ` · ${exercise.defaultLoadHint}` : ''}
                </p>
              </div>
              <span
                className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-white"
                style={{ background: accent }}
                aria-hidden
              >
                ▶
              </span>
            </button>
          ))}
        </div>
      </div>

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
