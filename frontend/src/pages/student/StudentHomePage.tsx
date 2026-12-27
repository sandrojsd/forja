import { useAuth } from '../../auth/AuthContext'
import { Panel } from '../../components/ui'

export function StudentHomePage() {
  const { user, studentProfile } = useAuth()
  const accent = user?.primaryColor || '#E85D04'

  return (
    <div className="space-y-4">
      <Panel className="overflow-hidden !p-0">
        <div className="h-2" style={{ background: accent }} />
        <div className="p-5">
          <p className="text-xs font-700 uppercase tracking-wide text-muted">Bem-vindo(a)</p>
          <h1 className="mt-1 font-display text-2xl font-800 tracking-tight">{user?.fullName}</h1>
          <p className="mt-2 text-sm text-muted">
            Treinando com <strong style={{ color: accent }}>{user?.tenantName}</strong>
          </p>
          {studentProfile?.goal ? (
            <p className="mt-4 rounded-xl bg-forge-50 px-3 py-2 text-sm">
              Objetivo: <strong>{studentProfile.goal}</strong>
            </p>
          ) : null}
          {studentProfile?.planName ? (
            <p className="mt-2 text-sm text-muted">Plano {studentProfile.planName}</p>
          ) : null}
        </div>
      </Panel>

      <Panel>
        <h2 className="font-display text-lg font-700">Próximos passos</h2>
        <p className="mt-1 text-sm text-muted">
          Na Fase 2 você verá mapa muscular, treino do dia e histórico por aqui.
        </p>
      </Panel>
    </div>
  )
}
