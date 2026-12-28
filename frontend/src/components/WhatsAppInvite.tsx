import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { branding } from '../lib/branding'
import { whatsAppUrl } from '../lib/format'
import type { Student } from '../types'
import { Button } from './ui'

export function WhatsAppInvite({ student }: { student: Student }) {
  const { user } = useAuth()
  const [status, setStatus] = useState<'idle' | 'copied' | 'failed'>('idle')

  if (!student.hasPortalAccess || !student.email) return null

  const firstName = student.fullName.trim().split(' ')[0]
  const message =
    `Oi, ${firstName}! Seu acesso ao app de treinos da ${branding(user).brandName} está pronto.\n\n` +
    `Acesse: ${window.location.origin}/login\n` +
    `E-mail de login: ${student.email}\n\n` +
    'Por lá você acompanha seus treinos e registra sua evolução. Bons treinos!'

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(message)
      setStatus('copied')
      window.setTimeout(() => setStatus('idle'), 2500)
    } catch {
      setStatus('failed')
    }
  }

  return (
    <div className="flex flex-wrap items-center gap-2">
      <Button type="button" variant="secondary" className="!px-3 !py-2 !text-xs" onClick={() => void copy()}>
        {status === 'copied' ? 'Convite copiado!' : 'Copiar convite WhatsApp'}
      </Button>
      <a
        className="inline-flex items-center rounded-xl border border-emerald-200 bg-emerald-50 px-3 py-2 text-xs font-600 text-emerald-800 transition hover:bg-emerald-100"
        href={whatsAppUrl(student.whatsApp, message)}
        target="_blank"
        rel="noreferrer"
      >
        Enviar pelo WhatsApp
      </a>
      {status === 'failed' ? (
        <textarea
          readOnly
          aria-label="Texto do convite"
          className="w-full rounded-xl border border-line bg-canvas p-2 text-xs"
          rows={5}
          value={message}
          onFocus={(e) => e.currentTarget.select()}
          autoFocus
        />
      ) : null}
    </div>
  )
}
