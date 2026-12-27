import { Link } from 'react-router-dom'
import { useAuth } from '../../auth/AuthContext'
import { Panel } from '../../components/ui'

const links = [
  { to: '/aluno/mapa', title: 'Mapa muscular', desc: 'Explore grupos musculares e abra exercícios com vídeo e registro de série.' },
  { to: '/aluno/treino', title: 'Treino de hoje', desc: 'Veja o plano ativo atribuído pela sua personal e registre as séries.' },
  { to: '/aluno/historico', title: 'Histórico', desc: 'Acompanhe cargas, repetições e a progressão por exercício.' },
]

export function StudentHomePage() {
  const { user, studentProfile } = useAuth()
  const accent = user?.primaryColor || '#E85D04'

  return (
    <div className="space-y-4">
      <Panel>
        <p className="text-xs font-700 uppercase tracking-wide" style={{ color: accent }}>
          {user?.tenantName}
        </p>
        <h1 className="mt-1 font-display text-3xl font-800 tracking-tight">
          Olá, {studentProfile?.fullName?.split(' ')[0] || user?.fullName}
        </h1>
        <p className="mt-2 text-sm text-muted">
          {studentProfile?.goal
            ? `Objetivo: ${studentProfile.goal}`
            : 'Seu portal de treino está pronto.'}
          {studentProfile?.planName ? ` · Plano ${studentProfile.planName}` : ''}
        </p>
      </Panel>

      <div className="space-y-3">
        {links.map((link) => (
          <Link
            key={link.to}
            to={link.to}
            className="block rounded-2xl border border-line bg-white p-4 transition hover:border-forge-300"
          >
            <p className="font-display text-lg font-700" style={{ color: accent }}>
              {link.title}
            </p>
            <p className="mt-1 text-sm text-muted">{link.desc}</p>
          </Link>
        ))}
      </div>
    </div>
  )
}
