import { useState } from 'react'
import { mediaUrl } from '../lib/api'
import { versionedLogo } from '../lib/branding'

export function BrandMark({
  size = 'md',
  name,
  logoUrl,
}: {
  size?: 'sm' | 'md' | 'lg'
  name?: string
  logoUrl?: string | null
}) {
  const [failedSrc, setFailedSrc] = useState<string>()
  const box = size === 'lg' ? 'h-12 w-12 text-xl' : size === 'sm' ? 'h-8 w-8 text-sm' : 'h-10 w-10 text-base'
  const logo = mediaUrl(logoUrl)
  const src = logo ? versionedLogo(logo) : undefined

  if (src && src !== failedSrc) {
    return (
      <img
        src={src}
        alt={name ? `Logo ${name}` : 'Logo'}
        className={`${box} shrink-0 rounded-xl border border-line bg-white object-contain`}
        onError={() => setFailedSrc(src)}
      />
    )
  }

  return (
    <div
      className={`inline-flex ${box} shrink-0 items-center justify-center rounded-xl font-display font-800 text-white shadow-sm`}
      style={{ background: 'var(--tenant-accent, var(--color-forge-500))' }}
    >
      {name?.charAt(0).toUpperCase() || 'F'}
    </div>
  )
}
