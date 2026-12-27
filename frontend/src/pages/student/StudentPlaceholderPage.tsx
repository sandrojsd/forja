import { Panel } from '../../components/ui'
import { useAuth } from '../../auth/AuthContext'

export function StudentPlaceholderPage({ title }: { title: string }) {
  const { user } = useAuth()
  const accent = user?.primaryColor || '#E85D04'

  return (
    <Panel>
      <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
        Em breve na Fase 2
      </p>
      <h1 className="mt-2 font-display text-2xl font-800 tracking-tight">{title}</h1>
      <p className="mt-2 text-sm text-muted">
        Este espaço já está preparado no portal do aluno. O conteúdo completo chega na próxima fase.
      </p>
      <div
        className="mt-6 flex h-40 items-center justify-center rounded-2xl border border-dashed border-line text-sm font-600 text-muted"
        style={{ background: `${accent}10` }}
      >
        Placeholder · {title}
      </div>
    </Panel>
  )
}
