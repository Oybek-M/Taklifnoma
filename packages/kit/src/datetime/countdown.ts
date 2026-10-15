export interface CountdownResult {
  days: number
  hours: number
  minutes: number
  seconds: number
  done: boolean
}

/**
 * Calculates countdown from nowMs to targetIso.
 * If nowMs >= targetIso, returns all 0 and done: true.
 */
export function getCountdown(targetIso: string, nowMs: number): CountdownResult {
  const targetMs = Date.parse(targetIso)
  if (Number.isNaN(targetMs)) {
    throw new Error(`Invalid target ISO date string: "${targetIso}"`)
  }

  const diffMs = targetMs - nowMs
  if (diffMs <= 0) {
    return {
      days: 0,
      hours: 0,
      minutes: 0,
      seconds: 0,
      done: true,
    }
  }

  const totalSeconds = Math.floor(diffMs / 1000)
  const seconds = totalSeconds % 60
  const totalMinutes = Math.floor(totalSeconds / 60)
  const minutes = totalMinutes % 60
  const totalHours = Math.floor(totalMinutes / 60)
  const hours = totalHours % 24
  const days = Math.floor(totalHours / 24)

  return {
    days,
    hours,
    minutes,
    seconds,
    done: false,
  }
}
