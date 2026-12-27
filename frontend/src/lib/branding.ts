import type { AuthUser } from '../types'

export const DEFAULT_ACCENT = '#E85D04'

// Sessions persisted before the branding fields existed only carry primaryColor/tenantName.
export function branding(user: AuthUser | null) {
  return {
    accent: user?.accentColor || user?.primaryColor || DEFAULT_ACCENT,
    brandName: user?.brandName || user?.tenantName || 'Forja',
  }
}

// Logos keep a fixed file name, so an in-page replacement needs a fresh image URL.
let logoVersion = 0

export function bumpLogoVersion() {
  logoVersion = Date.now()
}

export function versionedLogo(src: string) {
  return logoVersion ? `${src}?v=${logoVersion}` : src
}

const mix = (percent: number, base: string) => `color-mix(in srgb, var(--tenant-accent) ${percent}%, ${base})`

// Drives the shared palette from --tenant-accent; forge-700 stays red for errors.
const DEFAULT_PALETTE = {
  '--color-forge-50': '#fff7f2',
  '--color-forge-100': '#ffeadc',
  '--color-forge-200': '#ffd0b3',
  '--color-forge-300': '#ffad7a',
  '--color-forge-400': '#ff7d3a',
  '--color-forge-500': '#e85d04',
  '--color-forge-600': '#d00000',
}

export function accentStyle(accent: string): Record<string, string> {
  if (accent.toUpperCase() === DEFAULT_ACCENT) return { '--tenant-accent': accent, ...DEFAULT_PALETTE }
  return {
    '--tenant-accent': accent,
    '--color-forge-50': mix(6, 'white'),
    '--color-forge-100': mix(14, 'white'),
    '--color-forge-200': mix(28, 'white'),
    '--color-forge-300': mix(48, 'white'),
    '--color-forge-400': mix(75, 'white'),
    '--color-forge-500': 'var(--tenant-accent)',
    '--color-forge-600': mix(85, 'black'),
  }
}
