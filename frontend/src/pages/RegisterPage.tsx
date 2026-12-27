import type { FormEvent } from 'react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { BrandMark } from '../components/BrandMark'
import { Button, Field, Input, Panel } from '../components/ui'
import { useAuth } from '../auth/AuthContext'

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const [form, setForm] = useState({
    tenantName: '',
    fullName: '',
    email: '',
    password: '',
    primaryColor: '#E85D04',
  })
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError('')
    try {
      await register(form)
      navigate('/app')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Não foi possível cadastrar')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="mx-auto flex min-h-screen max-w-lg flex-col justify-center px-4 py-10">
      <div className="mb-8 text-center">
        <div className="mb-4 flex justify-center">
          <BrandMark size="lg" />
        </div>
        <h1 className="font-display text-3xl font-800 tracking-tight">Criar sua Forja</h1>
        <p className="mt-2 text-sm text-muted">Cadastre seu studio e comece a gerir alunos em minutos.</p>
      </div>

      <Panel>
        <form className="grid gap-4 sm:grid-cols-2" onSubmit={onSubmit}>
          <div className="sm:col-span-2">
            <Field label="Nome do studio / personal">
              <Input
                value={form.tenantName}
                onChange={(e) => setForm({ ...form, tenantName: e.target.value })}
                required
                placeholder="Ex.: Laélia Trindade Personal"
              />
            </Field>
          </div>
          <Field label="Seu nome">
            <Input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
          </Field>
          <Field label="Cor da marca">
            <Input
              type="color"
              value={form.primaryColor}
              onChange={(e) => setForm({ ...form, primaryColor: e.target.value })}
              className="h-11 !p-1"
            />
          </Field>
          <Field label="E-mail">
            <Input
              type="email"
              value={form.email}
              onChange={(e) => setForm({ ...form, email: e.target.value })}
              required
            />
          </Field>
          <Field label="Senha">
            <Input
              type="password"
              value={form.password}
              onChange={(e) => setForm({ ...form, password: e.target.value })}
              required
              minLength={6}
            />
          </Field>
          {error ? <p className="sm:col-span-2 text-sm text-forge-700">{error}</p> : null}
          <div className="sm:col-span-2">
            <Button type="submit" className="w-full" disabled={loading}>
              {loading ? 'Criando…' : 'Criar tenant'}
            </Button>
          </div>
        </form>
      </Panel>

      <p className="mt-5 text-center text-sm text-muted">
        Já tem conta?{' '}
        <Link className="font-600 text-forge-600 hover:underline" to="/login">
          Entrar
        </Link>
      </p>
    </div>
  )
}
