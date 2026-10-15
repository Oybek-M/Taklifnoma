export interface TashkentParts {
  year: number
  month: number // 1 - 12
  day: number
  hour: number
  minute: number
  weekday: number // 0 = Monday ... 6 = Sunday
}

const TASHKENT_OFFSET_MS = 5 * 60 * 60 * 1000 // UTC+05:00

/**
 * Parses an ISO datetime string and returns parts in Asia/Tashkent (UTC+05:00).
 * No Intl or local browser timezone dependencies.
 */
export function toTashkentParts(iso: string): TashkentParts {
  const timestamp = Date.parse(iso)
  if (Number.isNaN(timestamp)) {
    throw new Error(`Invalid ISO date string: "${iso}"`)
  }

  const tashkentDate = new Date(timestamp + TASHKENT_OFFSET_MS)

  const jsDay = tashkentDate.getUTCDay()
  // JavaScript Date: 0 = Sunday, 1 = Monday ... 6 = Saturday
  // Specification: 0 = Monday ... 6 = Sunday
  const weekday = jsDay === 0 ? 6 : jsDay - 1

  return {
    year: tashkentDate.getUTCFullYear(),
    month: tashkentDate.getUTCMonth() + 1,
    day: tashkentDate.getUTCDate(),
    hour: tashkentDate.getUTCHours(),
    minute: tashkentDate.getUTCMinutes(),
    weekday,
  }
}
