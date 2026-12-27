import type { BodySide } from '../types'

const FRONT_REGIONS: { id: string; label: string; d: string }[] = [
  { id: 'Ombros', label: 'Ombros', d: 'M70 78 C78 62 100 58 112 72 C124 58 146 62 154 78 L148 96 C136 88 118 86 112 92 C106 86 88 88 76 96 Z' },
  { id: 'Peito', label: 'Peito', d: 'M78 96 C92 88 108 88 112 94 C116 88 132 88 146 96 L142 128 C128 136 116 136 112 132 C108 136 96 136 82 128 Z' },
  { id: 'Bíceps', label: 'Bíceps', d: 'M58 100 C66 96 74 100 76 112 L70 150 C62 152 54 146 52 136 Z M146 112 C148 100 156 96 166 100 L172 136 C170 146 162 152 154 150 Z' },
  { id: 'Antebraços', label: 'Antebraços', d: 'M52 138 C58 136 66 140 68 152 L62 190 C54 192 46 186 44 174 Z M156 152 C158 140 166 136 172 138 L180 174 C178 186 170 192 162 190 Z' },
  { id: 'Abdômen', label: 'Abdômen', d: 'M88 130 C100 128 124 128 136 130 L132 178 C120 186 104 186 92 178 Z' },
  { id: 'Quadríceps', label: 'Quadríceps', d: 'M86 180 C98 176 110 176 112 182 C114 176 126 176 138 180 L136 250 C124 256 116 256 112 250 C108 256 100 256 88 250 Z' },
  { id: 'Panturrilhas', label: 'Panturrilhas', d: 'M90 252 C100 250 108 250 112 254 C116 250 124 250 134 252 L132 300 C122 306 116 306 112 300 C108 306 102 306 92 300 Z' },
]

const BACK_REGIONS: { id: string; label: string; d: string }[] = [
  { id: 'Ombros', label: 'Ombros', d: 'M70 78 C78 62 100 58 112 72 C124 58 146 62 154 78 L148 96 C136 88 118 86 112 92 C106 86 88 88 76 96 Z' },
  { id: 'Costas', label: 'Costas', d: 'M78 96 C92 88 108 88 112 94 C116 88 132 88 146 96 L140 170 C126 178 116 178 112 172 C108 178 98 178 84 170 Z' },
  { id: 'Tríceps', label: 'Tríceps', d: 'M58 100 C66 96 74 100 76 112 L70 150 C62 152 54 146 52 136 Z M146 112 C148 100 156 96 166 100 L172 136 C170 146 162 152 154 150 Z' },
  { id: 'Glúteos', label: 'Glúteos', d: 'M88 168 C100 164 124 164 136 168 L134 198 C122 206 102 206 90 198 Z' },
  { id: 'Posterior de Coxa', label: 'Posterior', d: 'M88 198 C100 194 112 194 112 200 C112 194 124 194 136 198 L134 258 C122 264 116 264 112 258 C108 264 102 264 90 258 Z' },
  { id: 'Panturrilhas', label: 'Panturrilhas', d: 'M90 260 C100 258 108 258 112 262 C116 258 124 258 134 260 L132 300 C122 306 116 306 112 300 C108 306 102 306 92 300 Z' },
]

export function BodyMapSvg({
  side,
  selected,
  accent,
  onSelect,
}: {
  side: BodySide
  selected: string | null
  accent: string
  onSelect: (muscleGroup: string) => void
}) {
  const regions = side === 'Front' ? FRONT_REGIONS : BACK_REGIONS

  return (
    <svg viewBox="0 0 224 320" className="mx-auto h-auto w-full max-w-[280px]" role="img" aria-label={`Mapa muscular ${side === 'Front' ? 'frente' : 'costas'}`}>
      <defs>
        <linearGradient id="bodyFill" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor="#f3ebe4" />
          <stop offset="100%" stopColor="#e4d6cb" />
        </linearGradient>
      </defs>
      {/* Silhouette */}
      <ellipse cx="112" cy="42" rx="28" ry="32" fill="url(#bodyFill)" stroke="#d4c4b6" strokeWidth="2" />
      <path
        d="M78 74 C90 68 134 68 146 74 L168 110 C172 130 168 150 160 160 L148 170 L140 300 C130 308 116 310 112 304 C108 310 94 308 84 300 L76 170 L64 160 C56 150 52 130 56 110 Z"
        fill="url(#bodyFill)"
        stroke="#d4c4b6"
        strokeWidth="2"
      />
      {regions.map((region) => {
        const active = selected === region.id
        return (
          <path
            key={region.id}
            d={region.d}
            fill={active ? accent : `${accent}33`}
            stroke={active ? accent : `${accent}88`}
            strokeWidth={active ? 2.5 : 1.5}
            className="cursor-pointer transition-all duration-200 hover:opacity-90"
            onClick={() => onSelect(region.id)}
          >
            <title>{region.label}</title>
          </path>
        )
      })}
    </svg>
  )
}
