import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { BrandMark } from '../components/BrandMark'
import { Button } from '../components/ui'
import { useAuth } from '../auth/AuthContext'
import { accentStyle, branding } from '../lib/branding'

const activeStyle = { background: 'var(--tenant-accent)', color: '#fff' }

const links = [
  { to: '/app', label: 'Dashboard', end: true, short: 'Home' },
  { to: '/app/alunos', label: 'Alunos', short: 'Alunos' },
  { to: '/app/pagamentos', label: 'Pagamentos', short: '$$' },
  { to: '/app/exercicios', label: 'Exercícios', short: 'Exerc.' },
  { to: '/app/videos', label: 'Vídeos', short: 'Vídeos' },
  { to: '/app/treinos', label: 'Treinos', short: 'Treinos' },
  { to: '/app/configuracoes', label: 'Config', short: 'Config' },
]

export function PersonalLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const { accent, brandName } = branding(user)

  return (
    <div className="min-h-screen pb-28 sm:pb-8" style={accentStyle(accent)}>
      <header className="sticky top-0 z-20 border-b border-line/80 bg-white/85 backdrop-blur">
        <div className="mx-auto flex max-w-6xl items-center justify-between gap-3 px-4 py-3">
          <div className="flex min-w-0 items-center gap-3">
            <BrandMark size="sm" name={brandName} logoUrl={user?.logoUrl} />
            <div className="min-w-0">
              <p className="line-clamp-2 break-words font-display text-base font-800 leading-tight tracking-tight lg:max-w-48 xl:max-w-64" title={brandName}>{brandName}</p>
              <p className="text-xs text-muted">Forja</p>
            </div>
          </div>
          <div className="hidden items-center gap-1 lg:flex">
            {links.map((link) => (
              <NavLink
                key={link.to}
                to={link.to}
                end={link.end}
                className={({ isActive }) =>
                  `rounded-xl px-2.5 py-2 text-sm font-600 transition ${isActive ? '' : 'text-muted hover:bg-forge-50 hover:text-ink'}`
                }
                style={({ isActive }) => (isActive ? activeStyle : undefined)}
              >
                {link.label}
              </NavLink>
            ))}
          </div>
          <div className="flex items-center gap-2">
            <span className="hidden text-sm text-muted md:inline lg:hidden">{user?.fullName}</span>
            <Button
              variant="secondary"
              className="!py-2"
              onClick={() => {
                logout()
                navigate('/login')
              }}
            >
              Sair
            </Button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-6xl px-4 py-6">
        <Outlet />
      </main>

      <nav className="fixed inset-x-0 bottom-0 z-20 border-t border-line bg-white/95 backdrop-blur lg:hidden">
        <div className="grid grid-cols-7 gap-0.5 px-1 py-2">
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) =>
                `rounded-xl px-0.5 py-2.5 text-center text-[10px] font-700 leading-tight sm:text-xs ${isActive ? '' : 'text-muted'}`
              }
              style={({ isActive }) => (isActive ? activeStyle : undefined)}
            >
              {link.short}
            </NavLink>
          ))}
        </div>
      </nav>
    </div>
  )
}
