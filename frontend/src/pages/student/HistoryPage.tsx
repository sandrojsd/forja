import { useEffect, useMemo, useState } from 'react'
import { useAuth } from '../../auth/AuthContext'
import { EmptyState, Panel } from '../../components/ui'
import { api } from '../../lib/api'
import type { WorkoutHistory } from '../../types'

function formatWhen(iso: string) {
  return new Date(iso).toLocaleString('pt-BR', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  })
}

const difficultyLabel: Record<string, string> = {
  Facil: 'Fácil',
  Moderado: 'Moderado',
  Dificil: 'Difícil',
  Falha: 'Falha',
}

export function HistoryPage() {
  const { user } = useAuth()
  const accent = user?.primaryColor || '#E85D04'
  const [history, setHistory] = useState<WorkoutHistory | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    if (!user?.token) return
    setLoading(true)
    void api
      .myWorkoutHistory(user.token)
      .then(setHistory)
      .catch((err) => setError(err instanceof Error ? err.message : 'Erro ao carregar histórico'))
      .finally(() => setLoading(false))
  }, [user?.token])

  const grouped = useMemo(() => {
    const map = new Map<string, typeof history extends null ? never : NonNullable<typeof history>['logs']>()
    for (const log of history?.logs ?? []) {
      const key = new Date(log.performedAt).toLocaleDateString('pt-BR')
      const list = map.get(key) ?? []
      list.push(log)
      map.set(key, list)
    }
    return [...map.entries()]
  }, [history])

  return (
    <div className="space-y-4">
      <div>
        <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
          Portal do aluno
        </p>
        <h1 className="font-display text-2xl font-800 tracking-tight">Histórico</h1>
        <p className="mt-1 text-sm text-muted">Séries registradas e evolução de carga por exercício.</p>
      </div>

      {loading ? <p className="text-sm text-muted">Carregando…</p> : null}
      {error ? <p className="text-sm text-forge-700">{error}</p> : null}

      {history && history.progress.length > 0 ? (
        <Panel>
          <h2 className="font-display text-lg font-700">Progressão de carga</h2>
          <div className="mt-3 space-y-2">
            {history.progress.map((p) => (
              <div key={p.exerciseId} className="flex items-center justify-between gap-3 border-b border-line/70 py-2 last:border-0">
                <div>
                  <p className="text-sm font-700">{p.exerciseName}</p>
                  <p className="text-xs text-muted">{p.muscleGroup} · {p.totalSets} séries</p>
                </div>
                <div className="text-right text-sm">
                  <p className="font-700" style={{ color: accent }}>
                    máx {p.maxWeightKg ?? 0} kg
                  </p>
                  <p className="text-xs text-muted">última {p.lastWeightKg ?? 0} kg</p>
                </div>
              </div>
            ))}
          </div>
        </Panel>
      ) : null}

      {!loading && grouped.length === 0 ? (
        <EmptyState title="Nenhuma série ainda" description="Registre séries no mapa muscular ou no treino de hoje." />
      ) : null}

      {grouped.map(([date, logs]) => (
        <div key={date} className="space-y-2">
          <h3 className="text-xs font-700 uppercase tracking-wide text-muted">{date}</h3>
          {logs.map((log) => (
            <Panel key={log.id} className="!py-3">
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="font-700">{log.exerciseName}</p>
                  <p className="text-xs text-muted">
                    {log.reps} reps · {log.weightKg} kg · {difficultyLabel[log.difficulty] ?? log.difficulty}
                  </p>
                </div>
                <p className="text-xs text-muted">{formatWhen(log.performedAt)}</p>
              </div>
            </Panel>
          ))}
        </div>
      ))}
    </div>
  )
}
