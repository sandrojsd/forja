import { formatKg } from '../lib/format'

export function PrBadge({ weightKg, estimated1RmKg }: { weightKg: number; estimated1RmKg?: number | null }) {
  return (
    <span className="inline-flex items-center rounded-lg border border-amber-200 bg-amber-50 px-2 py-0.5 text-xs font-700 text-amber-800">
      PR {formatKg(weightKg)}
      {estimated1RmKg ? ` · 1RM est. ${formatKg(estimated1RmKg)}` : ''}
    </span>
  )
}

export function Sparkline({ values, color, className = '' }: { values: number[]; color: string; className?: string }) {
  if (values.length === 0) return null

  const series = values.length === 1 ? [values[0], values[0]] : values
  const min = Math.min(...series)
  const range = Math.max(...series) - min
  const points = series
    .map((v, i) => {
      const x = (i / (series.length - 1)) * 100
      const y = range === 0 ? 16 : 29 - ((v - min) / range) * 26
      return `${x.toFixed(2)},${y.toFixed(2)}`
    })
    .join(' ')

  return (
    <svg
      viewBox="0 0 100 32"
      preserveAspectRatio="none"
      className={`overflow-visible ${className}`}
      role="img"
      aria-label={`Evolução da carga: ${values.map(formatKg).join(', ')}`}
    >
      <polyline
        points={points}
        fill="none"
        stroke={color}
        strokeWidth={2}
        strokeLinecap="round"
        strokeLinejoin="round"
        vectorEffect="non-scaling-stroke"
      />
    </svg>
  )
}

export function WeightBar({ value, max, color }: { value: number; max: number; color: string }) {
  const width = max > 0 ? Math.min(100, (value / max) * 100) : 0
  return (
    <div className="h-1.5 overflow-hidden rounded-full bg-line">
      <div className="h-full rounded-full" style={{ width: `${width}%`, background: color }} />
    </div>
  )
}
