import { useEffect, useMemo, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { Button, EmptyState, Field, Input, PageHeader, Panel, Select, StatusBadge } from '../components/ui'
import { api, mediaUrl } from '../lib/api'
import { MUSCLE_GROUPS, type Exercise, type VideoStatus } from '../types'

const videoLabel: Record<VideoStatus, string> = {
  Pending: 'Sem vídeo',
  InReview: 'Em revisão',
  Approved: 'Aprovado',
}

type StatusFilter = '' | 'Pending' | 'InReview' | 'Approved' | 'Missing'

export function ExerciseVideosPage() {
  const { user } = useAuth()
  const [items, setItems] = useState<Exercise[]>([])
  const [muscleGroup, setMuscleGroup] = useState('')
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('')
  const [search, setSearch] = useState('')
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [loading, setLoading] = useState(true)
  const [videoUrlDrafts, setVideoUrlDrafts] = useState<Record<string, string>>({})
  const [busyId, setBusyId] = useState<string | null>(null)

  const load = async () => {
    if (!user?.token) return
    setLoading(true)
    setError('')
    try {
      const data = await api.listExercises(user.token, {
        muscleGroup: muscleGroup || undefined,
        search: search || undefined,
      })
      setItems(data)
      setVideoUrlDrafts(Object.fromEntries(data.map((e) => [e.id, e.videoUrl ?? ''])))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao carregar vídeos')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void load()
  }, [user?.token, muscleGroup])

  const filtered = useMemo(() => {
    return items.filter((e) => {
      if (statusFilter === 'Missing') return !e.videoUrl
      if (statusFilter === 'Pending') return e.videoStatus === 'Pending' || !e.videoUrl
      if (statusFilter === 'InReview') return e.videoStatus === 'InReview'
      if (statusFilter === 'Approved') return e.videoStatus === 'Approved'
      return true
    })
  }, [items, statusFilter])

  const saveVideoUrl = async (exercise: Exercise) => {
    if (!user?.token) return
    setBusyId(exercise.id)
    setError('')
    try {
      await api.updateExerciseVideo(user.token, exercise.id, {
        videoUrl: videoUrlDrafts[exercise.id] || null,
        videoStatus: exercise.videoStatus === 'Approved' ? 'Approved' : 'InReview',
        thumbnailUrl: exercise.thumbnailUrl,
      })
      setMessage(`Vídeo atualizado: ${exercise.name}`)
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao salvar vídeo')
    } finally {
      setBusyId(null)
    }
  }

  const upload = async (exercise: Exercise, file: File) => {
    if (!user?.token) return
    setBusyId(exercise.id)
    setError('')
    try {
      await api.uploadExerciseVideo(user.token, exercise.id, file)
      setMessage(`Upload concluído: ${exercise.name}`)
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro no upload')
    } finally {
      setBusyId(null)
    }
  }

  const setStatus = async (exercise: Exercise, videoStatus: VideoStatus) => {
    if (!user?.token) return
    setBusyId(exercise.id)
    setError('')
    try {
      await api.updateExerciseVideo(user.token, exercise.id, {
        videoUrl: exercise.videoUrl,
        videoStatus,
        thumbnailUrl: exercise.thumbnailUrl,
      })
      setMessage(
        videoStatus === 'Approved'
          ? `Vídeo aprovado: ${exercise.name}`
          : `Marcado em revisão: ${exercise.name}`,
      )
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao atualizar status')
    } finally {
      setBusyId(null)
    }
  }

  return (
    <div>
      <PageHeader
        title="Vídeos dos Exercícios"
        subtitle="Envie, revise e aprove MP4s por tenant — o catálogo global permanece intacto."
      />

      <Panel className="mb-4">
        <div className="grid gap-3 sm:grid-cols-4">
          <Field label="Busca">
            <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Nome do exercício" />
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
          <Field label="Status do vídeo">
            <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value as StatusFilter)}>
              <option value="">Todos</option>
              <option value="Missing">Sem vídeo</option>
              <option value="InReview">Em revisão</option>
              <option value="Approved">Aprovado</option>
            </Select>
          </Field>
          <div className="flex items-end">
            <Button variant="secondary" className="w-full" onClick={() => void load()}>
              Filtrar
            </Button>
          </div>
        </div>
      </Panel>

      {error ? <p className="mb-3 text-sm text-forge-700">{error}</p> : null}
      {message ? <p className="mb-3 text-sm text-emerald-700">{message}</p> : null}

      {loading ? <p className="text-sm text-muted">Carregando…</p> : null}
      {!loading && filtered.length === 0 ? (
        <EmptyState title="Nenhum exercício" description="Ajuste os filtros de grupo ou status." />
      ) : null}

      <div className="space-y-3">
        {filtered.map((exercise) => (
          <Panel key={exercise.id} className="space-y-3">
            <div className="flex flex-wrap items-start justify-between gap-2">
              <div>
                <h3 className="font-display text-lg font-700">{exercise.name}</h3>
                <p className="text-sm text-muted">
                  {exercise.muscleGroup}
                  {exercise.subMuscle ? ` · ${exercise.subMuscle}` : ''}
                  {exercise.isGlobal ? ' · Global' : ' · Custom'}
                </p>
              </div>
              <StatusBadge status={videoLabel[exercise.videoStatus]} />
            </div>

            {exercise.videoUrl ? (
              <video
                key={exercise.videoUrl}
                className="max-h-56 w-full rounded-xl bg-ink/5 object-contain"
                src={mediaUrl(exercise.videoUrl)}
                autoPlay
                muted
                loop
                playsInline
                controls
                preload="metadata"
              />
            ) : (
              <div className="flex h-36 items-center justify-center rounded-xl border border-dashed border-line bg-canvas text-sm text-muted">
                Sem vídeo enviado para este tenant
              </div>
            )}

            <div className="grid gap-3 lg:grid-cols-[1fr_auto_auto]">
              <Field label="URL do vídeo">
                <Input
                  value={videoUrlDrafts[exercise.id] ?? ''}
                  onChange={(e) => setVideoUrlDrafts((prev) => ({ ...prev, [exercise.id]: e.target.value }))}
                  placeholder="/media/tenants/seu-studio/exercises/agachamento-livre.mp4"
                />
              </Field>
              <div className="flex items-end gap-2">
                <Button
                  variant="secondary"
                  disabled={busyId === exercise.id}
                  onClick={() => void saveVideoUrl(exercise)}
                >
                  Salvar URL
                </Button>
                <label className="inline-flex cursor-pointer items-center justify-center rounded-xl border border-line bg-white px-4 py-2.5 text-sm font-600 hover:bg-forge-50">
                  Upload MP4
                  <input
                    type="file"
                    accept="video/mp4,video/webm,video/quicktime"
                    className="hidden"
                    disabled={busyId === exercise.id}
                    onChange={(e) => {
                      const file = e.target.files?.[0]
                      if (file) void upload(exercise, file)
                      e.target.value = ''
                    }}
                  />
                </label>
              </div>
              <div className="flex flex-wrap items-end gap-2">
                {exercise.videoStatus !== 'Approved' ? (
                  <Button disabled={busyId === exercise.id || !exercise.videoUrl} onClick={() => void setStatus(exercise, 'Approved')}>
                    Aprovar vídeo
                  </Button>
                ) : null}
                {exercise.videoStatus !== 'InReview' ? (
                  <Button
                    variant="secondary"
                    disabled={busyId === exercise.id || !exercise.videoUrl}
                    onClick={() => void setStatus(exercise, 'InReview')}
                  >
                    Marcar em revisão
                  </Button>
                ) : null}
              </div>
            </div>
          </Panel>
        ))}
      </div>
    </div>
  )
}
