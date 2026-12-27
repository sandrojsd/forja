import { useState } from 'react'
import { Button, Field, Input, Select } from './ui'
import { mediaUrl } from '../lib/api'
import type { SetDifficulty, VideoStatus } from '../types'

export type ModalExercise = {
  id: string
  exerciseId: string
  name: string
  muscleGroup: string
  subMuscle?: string | null
  instructions?: string | null
  tips?: string | null
  videoUrl?: string | null
  videoStatus: VideoStatus
  loadHint?: string | null
  sets?: number
  reps?: string
  workoutExerciseId?: string | null
}

export function ExerciseDetailModal({
  exercise,
  accent,
  onClose,
  onLog,
}: {
  exercise: ModalExercise
  accent: string
  onClose: () => void
  onLog: (payload: { reps: number; weightKg: number; difficulty: SetDifficulty }) => Promise<void>
}) {
  const [tab, setTab] = useState<'video' | 'anatomy'>('video')
  const [reps, setReps] = useState(exercise.reps?.split('-')[0] || '12')
  const [weightKg, setWeightKg] = useState('20')
  const [difficulty, setDifficulty] = useState<SetDifficulty>('Moderado')
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  const hasVideo = !!exercise.videoUrl
  const approved = exercise.videoStatus === 'Approved' && hasVideo
  const showPlayer = hasVideo && (approved || exercise.videoStatus === 'InReview')

  const submit = async () => {
    setSaving(true)
    setError('')
    setMessage('')
    try {
      await onLog({
        reps: Number(reps),
        weightKg: Number(weightKg),
        difficulty,
      })
      setMessage('Série registrada!')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Não foi possível registrar')
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="fixed inset-0 z-50 flex items-end justify-center bg-ink/40 p-0 sm:items-center sm:p-4" onClick={onClose}>
      <div
        className="max-h-[92vh] w-full max-w-4xl overflow-y-auto rounded-t-3xl bg-white shadow-xl sm:rounded-3xl"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="flex items-start justify-between gap-3 border-b border-line px-4 py-4 sm:px-6">
          <div>
            <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
              {exercise.muscleGroup}
              {exercise.subMuscle ? ` · ${exercise.subMuscle}` : ''}
            </p>
            <h2 className="font-display text-2xl font-800 tracking-tight">{exercise.name}</h2>
            {exercise.sets && exercise.reps ? (
              <p className="mt-1 text-sm text-muted">
                {exercise.sets}×{exercise.reps}
                {exercise.loadHint ? ` · ${exercise.loadHint}` : ''}
              </p>
            ) : null}
          </div>
          <button className="rounded-xl px-3 py-2 text-sm font-600 text-muted hover:bg-canvas" onClick={onClose}>
            Fechar
          </button>
        </div>

        <div className="grid gap-0 lg:grid-cols-2">
          <div className="border-b border-line p-4 sm:p-6 lg:border-b-0 lg:border-r">
            <div className="mb-3 flex gap-2">
              {(['video', 'anatomy'] as const).map((key) => (
                <button
                  key={key}
                  className={`rounded-full px-3 py-1.5 text-xs font-700 ${tab === key ? 'text-white' : 'bg-canvas text-muted'}`}
                  style={tab === key ? { background: accent } : undefined}
                  onClick={() => setTab(key)}
                >
                  {key === 'video' ? 'Vídeo IA' : 'Anatomia 3D'}
                </button>
              ))}
            </div>

            {tab === 'video' ? (
              showPlayer ? (
                <div className="relative overflow-hidden rounded-2xl bg-ink">
                  <video
                    key={exercise.videoUrl ?? exercise.id}
                    className="aspect-video w-full object-contain"
                    src={mediaUrl(exercise.videoUrl)}
                    autoPlay
                    loop
                    muted
                    playsInline
                    controls
                    preload="auto"
                  />
                  {approved ? (
                    <span className="absolute left-3 top-3 rounded-full bg-white/90 px-2.5 py-1 text-[11px] font-700 text-forge-700">
                      Vídeo gerado por IA
                    </span>
                  ) : (
                    <span className="absolute left-3 top-3 rounded-full bg-amber-100 px-2.5 py-1 text-[11px] font-700 text-amber-800">
                      Em revisão
                    </span>
                  )}
                </div>
              ) : (
                <div className="flex aspect-video flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-forge-50 px-4 text-center">
                  <span className="rounded-full bg-amber-100 px-3 py-1 text-xs font-700 text-amber-800">Em revisão</span>
                  <p className="mt-3 font-display text-lg font-700 text-ink">Vídeo em produção</p>
                  <p className="mt-1 text-sm text-muted">O vídeo de IA deste exercício ainda está sendo revisado.</p>
                  <div
                    className="mt-4 h-24 w-16 rounded-full opacity-40"
                    style={{
                      background: `linear-gradient(180deg, ${accent}, transparent)`,
                      clipPath: 'polygon(30% 0, 70% 0, 90% 35%, 80% 100%, 20% 100%, 10% 35%)',
                    }}
                  />
                </div>
              )
            ) : (
              <div className="flex aspect-video flex-col items-center justify-center rounded-2xl bg-canvas">
                <div
                  className="h-40 w-24 animate-pulse rounded-[40%] opacity-70"
                  style={{ background: `linear-gradient(160deg, ${accent}, #ffd0b3)` }}
                />
                <p className="mt-3 text-sm font-600 text-muted">Visualização anatômica 3D (prévia)</p>
              </div>
            )}
          </div>

          <div className="space-y-5 p-4 sm:p-6">
            <section>
              <h3 className="font-display text-lg font-700">Como executar</h3>
              <p className="mt-2 text-sm leading-relaxed text-muted">
                {exercise.instructions || 'Siga a orientação da sua personal e mantenha a execução controlada.'}
              </p>
              {exercise.tips ? (
                <div className="mt-3 border-l-4 pl-3 text-sm text-ink" style={{ borderColor: accent }}>
                  <p className="font-700">Dica</p>
                  <p className="mt-1 text-muted">{exercise.tips}</p>
                </div>
              ) : null}
            </section>

            <section className="space-y-3">
              <h3 className="font-display text-lg font-700">Registrar série</h3>
              <Field label="Quantidade de repetições">
                <Input type="number" min={1} value={reps} onChange={(e) => setReps(e.target.value)} />
              </Field>
              <Field label="Carga em kg">
                <Input type="number" min={0} step="0.5" value={weightKg} onChange={(e) => setWeightKg(e.target.value)} />
              </Field>
              <Field label="Como foi?">
                <Select value={difficulty} onChange={(e) => setDifficulty(e.target.value as SetDifficulty)}>
                  <option value="Facil">Fácil</option>
                  <option value="Moderado">Moderado</option>
                  <option value="Dificil">Difícil</option>
                  <option value="Falha">Falha muscular</option>
                </Select>
              </Field>
              {error ? <p className="text-sm text-forge-700">{error}</p> : null}
              {message ? <p className="text-sm text-emerald-700">{message}</p> : null}
              <Button className="w-full !bg-forge-600 hover:!bg-forge-700" disabled={saving} onClick={() => void submit()}>
                {saving ? 'Salvando…' : 'Registrar série'}
              </Button>
            </section>
          </div>
        </div>
      </div>
    </div>
  )
}
