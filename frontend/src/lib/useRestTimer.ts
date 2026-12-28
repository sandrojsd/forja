import { useEffect, useState } from 'react'

export function useRestTimer(initialSeconds: number) {
  const [duration, setDuration] = useState(initialSeconds)
  const [remainingMs, setRemainingMs] = useState(initialSeconds * 1000)
  const [endsAt, setEndsAt] = useState<number | null>(null)

  // Derived from a deadline so the countdown stays correct when the tab is throttled.
  useEffect(() => {
    if (endsAt === null) return
    const id = window.setInterval(() => {
      const left = Math.max(0, endsAt - Date.now())
      setRemainingMs(left)
      if (left === 0) setEndsAt(null)
    }, 200)
    return () => window.clearInterval(id)
  }, [endsAt])

  const run = (ms: number) => {
    setRemainingMs(ms)
    setEndsAt(Date.now() + ms)
  }

  return {
    duration,
    remainingMs,
    running: endsAt !== null,
    start: () => run(remainingMs > 0 ? remainingMs : duration * 1000),
    restart: () => run(duration * 1000),
    pause: () => {
      if (endsAt === null) return
      setRemainingMs(Math.max(0, endsAt - Date.now()))
      setEndsAt(null)
    },
    reset: () => {
      setEndsAt(null)
      setRemainingMs(duration * 1000)
    },
    select: (seconds: number) => {
      setEndsAt(null)
      setDuration(seconds)
      setRemainingMs(seconds * 1000)
    },
  }
}
