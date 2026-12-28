import type { useRestTimer } from '../lib/useRestTimer'
import { Button } from './ui'

const PRESETS = [45, 60, 90, 120]

export function RestTimer({
  timer,
  accent,
  autoStart,
  onAutoStartChange,
}: {
  timer: ReturnType<typeof useRestTimer>
  accent: string
  autoStart: boolean
  onAutoStartChange: (value: boolean) => void
}) {
  const { duration, remainingMs, running } = timer
  const seconds = Math.ceil(remainingMs / 1000)
  const clock = `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`
  const elapsed = 100 - (remainingMs / (duration * 1000)) * 100
  const presets = PRESETS.includes(duration) ? PRESETS : [...PRESETS, duration].sort((a, b) => a - b)

  return (
    <section className="rounded-2xl border border-line bg-canvas/60 p-3">
      <div className="flex items-center justify-between gap-3">
        <h3 className="font-display text-sm font-700">Timer de descanso</h3>
        <p className="font-display text-2xl font-800 tabular-nums" role="timer">
          {clock}
        </p>
      </div>

      <div
        className="mt-2 h-2 overflow-hidden rounded-full bg-line"
        role="progressbar"
        aria-label="Progresso do descanso"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={Math.round(elapsed)}
      >
        <div
          className="h-full rounded-full transition-[width] duration-200 ease-linear"
          style={{ width: `${elapsed}%`, background: accent }}
        />
      </div>
      {seconds === 0 ? <p className="mt-2 text-sm font-600 text-emerald-700">Descanso concluído. Bora!</p> : null}

      <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap gap-1.5">
          {presets.map((preset) => (
            <button
              key={preset}
              type="button"
              className={`rounded-full px-2.5 py-1 text-xs font-700 ${duration === preset ? 'text-white' : 'border border-line bg-white text-muted'}`}
              style={duration === preset ? { background: accent } : undefined}
              aria-pressed={duration === preset}
              onClick={() => timer.select(preset)}
            >
              {preset}s
            </button>
          ))}
        </div>
        <div className="flex gap-1.5">
          <Button type="button" variant="secondary" className="!px-3 !py-1.5 !text-xs" onClick={running ? timer.pause : timer.start}>
            {running ? 'Pausar' : 'Iniciar'}
          </Button>
          <Button type="button" variant="ghost" className="!px-3 !py-1.5 !text-xs" onClick={timer.reset}>
            Zerar
          </Button>
        </div>
      </div>

      <label className="mt-3 flex items-center gap-2 text-xs text-muted">
        <input
          type="checkbox"
          checked={autoStart}
          onChange={(e) => onAutoStartChange(e.target.checked)}
          style={{ accentColor: accent }}
        />
        Iniciar automaticamente ao registrar série
      </label>
    </section>
  )
}
