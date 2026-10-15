import type { Locale } from '../schema/index.js'
import { MONTHS, WEEKDAYS } from './tables.js'
import { toTashkentParts } from './tashkent.js'

export function formatTime(iso: string): string {
  const parts = toTashkentParts(iso)
  const hh = String(parts.hour).padStart(2, '0')
  const mm = String(parts.minute).padStart(2, '0')
  return `${hh}:${mm}`
}

export function formatWeekday(iso: string, locale: Locale): string {
  const parts = toTashkentParts(iso)
  const weekdayList = WEEKDAYS[locale]
  return weekdayList[parts.weekday] ?? ''
}

export function formatDate(iso: string, locale: Locale): string {
  const parts = toTashkentParts(iso)
  const monthList = MONTHS[locale]
  const weekdayList = WEEKDAYS[locale]
  const monthName = monthList[parts.month - 1] ?? ''
  const weekdayName = weekdayList[parts.weekday] ?? ''

  switch (locale) {
    case 'uz-Latn':
      return `${parts.day}-${monthName}, ${parts.year}-yil, ${weekdayName}`
    case 'uz-Cyrl':
      return `${parts.day}-${monthName}, ${parts.year}-йил, ${weekdayName}`
    case 'ru':
      return `${parts.day} ${monthName} ${parts.year} г., ${weekdayName}`
    case 'en':
      return `${weekdayName}, ${parts.day} ${monthName} ${parts.year}`
  }
}

export function formatDateTime(iso: string, locale: Locale): string {
  return `${formatDate(iso, locale)}, ${formatTime(iso)}`
}
