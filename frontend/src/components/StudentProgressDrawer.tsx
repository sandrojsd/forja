import { useEffect, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { Sparkline, WeightBar } from './progress'
import { Button, Panel } from './ui'
import { api } from '../lib/api'
import { branding } from '../lib/branding'
import { formatKg, formatSets } from '../lib/format'
import type { Student, StudentProgress } from '../types'

export function StudentProgressDrawer({ student, onClose }: { student: Student; onClose: () => void }) {
  const { user } = useAuth()
  const { accent } = branding(user)
  const [progress, setProgress] = useState<StudentProgress | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!user?.token) return
    void api
      .studentProgress(user.token, student.id)
      .then(setProgress)
      .catch((err) => setError(err instanceof Error ? err.message : 'Erro ao carregar progresso'))
  }, [user?.token, student.id])

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-ink/40" onClick={onClose}>
      <div
        role="dialog"
        aria-label={`Progresso de ${student.fullName}`}
        className="h-full w-full max-w-md space-y-4 overflow-y-auto bg-canvas p-4 shadow-xl sm:p-6"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="flex items-start justify-between gap-3">
          <div>
            <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
              Progresso
            </p>
            <h2 className="font-display text-2xl font-800 tracking-tight">{student.fullName}</h2>
          </div>
          <Button variant="ghost" className="!px-3 !py-2" onClick={onClose}>
            Fechar
          </Button>
        </div>

        {error ? <p className="text-sm text-forge-700">{error}</p> : null}
        {!progress && !error ? <p className="text-sm text-muted">Carregando…</p> : null}

        {progress ? (
          <>
            <div className="grid grid-cols-2 gap-2">
              <Stat label="Treinos em 7 dias" value={String(progress.sessionsLast7Days)} />
              <Stat label="Treinos em 30 dias" value={String(progress.sessionsLast30Days)} />
              <Stat
                label="Último treino"
                value={progress.lastWorkoutAt ? new Date(progress.lastWorkoutAt).toLocaleDateString('pt-BR') : 'Nunca'}
              />
              <Stat label="Séries no total" value={String(progress.totalSets)} />
            </div>

            <Panel>
              <h3 className="font-display text-lg font-700">Exercícios com mais evolução</h3>
              {progress.topProgressedExercises.length === 0 ? (
                <p className="mt-2 text-sm text-muted">Nenhuma série registrada ainda.</p>
              ) : (
                <ul className="mt-3 space-y-3">
                  {progress.topProgressedExercises.map((ex) => (
                    <li key={ex.exerciseId} className="space-y-1.5">
                      <div>
                        <p className="text-sm font-700">{ex.exerciseName}</p>
                        <p className="text-xs text-muted">{ex.muscleGroup} · {formatSets(ex.totalSets)}</p>
                      </div>
                      {ex.recentSessions.length > 1 ? (
                        <Sparkline
                          className="h-10 w-full"
                          color={accent}
                          values={ex.recentSessions.map((s) => s.bestWeightKg)}
                        />
                      ) : (
                        <WeightBar value={ex.latestWeightKg} max={ex.bestWeightKg} color={accent} />
                      )}
                      <p className="text-xs text-muted">
                        {ex.recentSessions.length > 1 ? `início ${formatKg(ex.recentSessions[0].bestWeightKg)} · ` : ''}
                        última {formatKg(ex.latestWeightKg)} · melhor {formatKg(ex.bestWeightKg)}
                      </p>
                    </li>
                  ))}
                </ul>
              )}
            </Panel>
          </>
        ) : null}
      </div>
    </div>
  )
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <Panel className="!p-3">
      <p className="text-xs font-600 uppercase tracking-wide text-muted">{label}</p>
      <p className="mt-1 font-display text-lg font-800">{value}</p>
    </Panel>
  )
}
