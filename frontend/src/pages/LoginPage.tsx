import type { FormEvent } from 'react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { BrandMark } from '../components/BrandMark'
import { Button, Field, Input, Panel } from '../components/ui'
import { useAuth } from '../auth/AuthContext'

const isDev = import.meta.env.DEV

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState(isDev ? 'laelia@forja.app' : '')
  const [password, setPassword] = useState(isDev ? 'Forja@123' : '')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError('')
    try {
      await login(email, password)
      const raw = localStorage.getItem('forja.auth')
      const role = raw ? (JSON.parse(raw) as { role: string }).role : 'Personal'
      navigate(role === 'Student' ? '/aluno' : '/app')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Não foi possível entrar')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="mx-auto flex min-h-screen max-w-md flex-col justify-center px-4 py-10">
      <div className="mb-8 text-center">
        <div className="mb-4 flex justify-center">
          <BrandMark size="lg" />
        </div>
        <h1 className="font-display text-4xl font-800 tracking-tight">Forja</h1>
        <p className="mt-2 text-sm text-muted">A plataforma do personal trainer.</p>
      </div>

      <Panel>
        <form className="space-y-4" onSubmit={onSubmit}>
          <Field label="E-mail">
            <Input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="username" />
          </Field>
          <Field label="Senha">
            <Input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
              autoComplete="current-password"
            />
          </Field>
          {error ? <p className="text-sm text-forge-700">{error}</p> : null}
          <Button type="submit" className="w-full" disabled={loading}>
            {loading ? 'Entrando…' : 'Entrar'}
          </Button>
        </form>
      </Panel>

      <p className="mt-5 text-center text-sm text-muted">
        Novo por aqui?{' '}
        <Link className="font-600 text-forge-600 hover:underline" to="/cadastro">
          Criar conta de personal
        </Link>
      </p>
      {isDev ? (
        <p className="mt-3 text-center text-xs text-muted">
          Demo: laelia@forja.app / Forja@123 · aluno: ana.souza@email.com / Aluno@123
        </p>
      ) : null}
    </div>
  )
}
