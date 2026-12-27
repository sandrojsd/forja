import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { BrandMark } from '../components/BrandMark'
import { Button } from '../components/ui'
import { useAuth } from '../auth/AuthContext'
import { accentStyle, branding } from '../lib/branding'

const links = [
  { to: '/aluno', label: 'Início', end: true },
  { to: '/aluno/mapa', label: 'Mapa muscular' },
  { to: '/aluno/treino', label: 'Treino de hoje' },
  { to: '/aluno/historico', label: 'Histórico' },
]

export function StudentLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const { accent, brandName } = branding(user)

  return (
    <div className="min-h-screen pb-24" style={accentStyle(accent)}>
      <header className="border-b border-line bg-white">
        <div className="mx-auto flex max-w-3xl items-center justify-between px-4 py-3">
          <div className="flex min-w-0 items-center gap-3">
            <BrandMark size="sm" name={brandName} logoUrl={user?.logoUrl} />
            <div className="min-w-0">
              <p className="truncate font-display text-base font-800 leading-tight">{brandName}</p>
              <p className="mt-0.5 text-xs text-muted">Área do aluno · Forja</p>
            </div>
          </div>
          <Button
            variant="ghost"
            className="!px-2"
            onClick={() => {
              logout()
              navigate('/login')
            }}
          >
            Sair
          </Button>
        </div>
      </header>

      <main className="mx-auto max-w-3xl px-4 py-6">
        <Outlet />
      </main>

      <nav className="fixed inset-x-0 bottom-0 border-t border-line bg-white/95 backdrop-blur">
        <div className="mx-auto grid max-w-3xl grid-cols-4 gap-1 px-2 py-2">
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) =>
                `rounded-xl px-1 py-2 text-center text-[11px] font-700 leading-tight ${
                  isActive ? 'text-white' : 'text-muted'
                }`
              }
              style={({ isActive }) => (isActive ? { background: accent } : undefined)}
            >
              {link.label}
            </NavLink>
          ))}
        </div>
      </nav>

      <div className="pointer-events-none fixed bottom-20 right-4 opacity-30 sm:bottom-6">
        <BrandMark size="sm" />
      </div>
    </div>
  )
}
