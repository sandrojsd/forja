import type { FormEvent } from 'react'
import { useEffect, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { BrandMark } from '../components/BrandMark'
import { Button, Field, Input, PageHeader, Panel, Select } from '../components/ui'
import { api } from '../lib/api'
import { accentStyle, bumpLogoVersion, DEFAULT_ACCENT } from '../lib/branding'
import type { TenantSettings } from '../types'

const ACCENT_PRESETS = ['#E85D04', '#E11D48', '#0F766E', '#1D4ED8', '#7C3AED', '#CA8A04']
const HEX_COLOR = /^#[0-9a-f]{6}$/i
const LOGO_TYPES = ['image/png', 'image/jpeg', 'image/webp']
const MAX_LOGO_BYTES = 2 * 1024 * 1024

function toForm(settings: TenantSettings) {
  return {
    brandName: settings.brandName,
    accentColor: settings.accentColor,
    whatsAppNumber: settings.whatsAppNumber ?? '',
    defaultMonthlyFee: settings.defaultMonthlyFee?.toString() ?? '',
    timeZoneId: settings.timeZoneId,
  }
}

export function SettingsPage() {
  const { user, refreshMe } = useAuth()
  const [settings, setSettings] = useState<TenantSettings | null>(null)
  const [form, setForm] = useState<ReturnType<typeof toForm> | null>(null)
  const [saving, setSaving] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    if (!user?.token) return
    void api
      .getTenantSettings(user.token)
      .then((data) => {
        setSettings(data)
        setForm(toForm(data))
      })
      .catch((err) => setError(err instanceof Error ? err.message : 'Erro ao carregar configurações'))
  }, [user?.token])

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    if (!user?.token || !form) return
    setSaving(true)
    setError('')
    setMessage('')
    try {
      const data = await api.updateTenantSettings(user.token, {
        brandName: form.brandName.trim(),
        accentColor: form.accentColor,
        whatsAppNumber: form.whatsAppNumber.trim() || null,
        defaultMonthlyFee: form.defaultMonthlyFee === '' ? null : Number(form.defaultMonthlyFee),
        timeZoneId: form.timeZoneId,
      })
      setSettings(data)
      setForm(toForm(data))
      await refreshMe()
      setMessage('Configurações salvas.')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao salvar configurações')
    } finally {
      setSaving(false)
    }
  }

  const uploadLogo = async (file: File) => {
    if (!user?.token) return
    setError('')
    setMessage('')
    if (!LOGO_TYPES.includes(file.type) || file.size > MAX_LOGO_BYTES) {
      setError('Envie uma imagem PNG, JPEG ou WebP de até 2 MB.')
      return
    }
    setUploading(true)
    try {
      // Only the saved settings change, so unsaved edits in the form survive the upload.
      const data = await api.uploadTenantLogo(user.token, file)
      bumpLogoVersion()
      setSettings(data)
      await refreshMe()
      setMessage('Logo atualizado.')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao enviar logo')
    } finally {
      setUploading(false)
    }
  }

  const previewAccent =
    form && HEX_COLOR.test(form.accentColor) ? form.accentColor : (settings?.accentColor ?? DEFAULT_ACCENT)

  return (
    <div style={accentStyle(previewAccent)}>
      <PageHeader title="Configurações" subtitle="Marca, contato e padrões da sua operação." />

      {message ? <p className="mb-3 text-sm text-emerald-700" role="status">{message}</p> : null}
      {error ? <p className="mb-3 text-sm text-forge-700" role="alert">{error}</p> : null}
      {!settings && !error ? <p className="text-sm text-muted">Carregando…</p> : null}

      {settings && form ? (
        <div className="grid items-start gap-4 lg:grid-cols-[1fr_320px]">
          <Panel>
            <form className="grid gap-4 sm:grid-cols-2" onSubmit={onSubmit}>
              <Field label="Nome da marca">
                <Input
                  value={form.brandName}
                  onChange={(e) => setForm({ ...form, brandName: e.target.value })}
                  maxLength={200}
                  required
                />
              </Field>
              <Field label="WhatsApp para contato dos alunos">
                <Input
                  type="tel"
                  placeholder="(11) 99999-9999"
                  value={form.whatsAppNumber}
                  onChange={(e) => setForm({ ...form, whatsAppNumber: e.target.value })}
                  maxLength={30}
                />
              </Field>

              <div className="space-y-2 sm:col-span-2">
                <span className="text-xs font-600 uppercase tracking-wide text-muted">Cor de destaque</span>
                <div className="flex flex-wrap items-center gap-2">
                  {ACCENT_PRESETS.map((color) => {
                    const selected = form.accentColor.toUpperCase() === color
                    return (
                      <button
                        key={color}
                        type="button"
                        aria-label={`Usar cor ${color}`}
                        aria-pressed={selected}
                        className={`h-9 w-9 rounded-full border-2 border-white ${selected ? 'ring-2 ring-ink' : 'ring-1 ring-line'}`}
                        style={{ background: color }}
                        onClick={() => setForm({ ...form, accentColor: color })}
                      />
                    )
                  })}
                  <input
                    type="color"
                    aria-label="Escolher cor personalizada"
                    className="h-9 w-11 cursor-pointer rounded-lg border border-line bg-white p-0.5"
                    value={previewAccent}
                    onChange={(e) => setForm({ ...form, accentColor: e.target.value.toUpperCase() })}
                  />
                  <Input
                    className="!w-32 font-600 uppercase"
                    aria-label="Cor em hexadecimal"
                    value={form.accentColor}
                    onChange={(e) => setForm({ ...form, accentColor: e.target.value.trim() })}
                    pattern="#[0-9a-fA-F]{6}"
                    title="Use um hex como #E85D04"
                    maxLength={7}
                    required
                  />
                </div>
              </div>

              <Field label="Mensalidade padrão (R$)">
                <Input
                  type="number"
                  min={0}
                  step="0.01"
                  value={form.defaultMonthlyFee}
                  onChange={(e) => setForm({ ...form, defaultMonthlyFee: e.target.value })}
                />
              </Field>
              <Field label="Fuso horário">
                <Select value={form.timeZoneId} onChange={(e) => setForm({ ...form, timeZoneId: e.target.value })}>
                  {settings.availableTimeZones.map((zone) => (
                    <option key={zone.id} value={zone.id}>
                      {zone.label}
                    </option>
                  ))}
                </Select>
              </Field>

              <div className="sm:col-span-2">
                <Button type="submit" disabled={saving}>
                  {saving ? 'Salvando…' : 'Salvar'}
                </Button>
              </div>
            </form>
          </Panel>

          <Panel className="space-y-4">
            <h2 className="font-display text-lg font-700">Logo e prévia</h2>
            <div className="flex items-center gap-3 rounded-xl border border-line bg-canvas p-3">
              <BrandMark size="lg" name={form.brandName} logoUrl={settings.logoUrl} />
              <div className="min-w-0">
                <p className="break-words font-display text-lg font-800 leading-tight">{form.brandName || settings.name}</p>
                <p className="text-xs font-700 uppercase tracking-wide" style={{ color: previewAccent }}>
                  Área do aluno
                </p>
              </div>
            </div>
            <Field label={uploading ? 'Enviando…' : 'Enviar novo logo'}>
              <Input
                type="file"
                accept={LOGO_TYPES.join(',')}
                disabled={uploading}
                onChange={(e) => {
                  const file = e.target.files?.[0]
                  e.target.value = ''
                  if (file) void uploadLogo(file)
                }}
              />
            </Field>
            <p className="text-xs text-muted">PNG, JPEG ou WebP com até 2 MB.</p>
          </Panel>
        </div>
      ) : null}
    </div>
  )
}
