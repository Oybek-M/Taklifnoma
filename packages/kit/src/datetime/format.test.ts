import { describe, expect, it } from 'vitest'
import { formatDate, formatDateTime, formatShortDate, formatTime, formatWeekday } from './format.js'

describe('Datetime Formatters', () => {
  const saturdaySample = '2026-11-21T18:00:00+05:00'

  it('formatDate matches specification for all 4 locales', () => {
    expect(formatDate(saturdaySample, 'uz-Latn')).toBe('21-noyabr, 2026-yil, shanba')
    expect(formatDate(saturdaySample, 'uz-Cyrl')).toBe('21-ноябрь, 2026-йил, шанба')
    expect(formatDate(saturdaySample, 'ru')).toBe('21 ноября 2026 г., суббота')
    expect(formatDate(saturdaySample, 'en')).toBe('Saturday, 21 November 2026')
  })

  it('formatTime matches specification for all 4 locales', () => {
    expect(formatTime(saturdaySample)).toBe('18:00')
  })

  it('formatWeekday matches specification for all 4 locales', () => {
    expect(formatWeekday(saturdaySample, 'uz-Latn')).toBe('shanba')
    expect(formatWeekday(saturdaySample, 'uz-Cyrl')).toBe('шанба')
    expect(formatWeekday(saturdaySample, 'ru')).toBe('суббота')
    expect(formatWeekday(saturdaySample, 'en')).toBe('Saturday')
  })

  it('formatDateTime matches specification for all 4 locales', () => {
    expect(formatDateTime(saturdaySample, 'uz-Latn')).toBe(
      '21-noyabr, 2026-yil, shanba, 18:00',
    )
    expect(formatDateTime(saturdaySample, 'uz-Cyrl')).toBe(
      '21-ноябрь, 2026-йил, шанба, 18:00',
    )
    expect(formatDateTime(saturdaySample, 'ru')).toBe(
      '21 ноября 2026 г., суббота, 18:00',
    )
    expect(formatDateTime(saturdaySample, 'en')).toBe(
      'Saturday, 21 November 2026, 18:00',
    )
  })

  it('formatShortDate formats short date correctly', () => {
    expect(formatShortDate(saturdaySample, 'uz-Latn')).toBe('21-noy')
    expect(formatShortDate(saturdaySample, 'uz-Cyrl')).toBe('21-ноя')
    expect(formatShortDate(saturdaySample, 'ru')).toBe('21 ноя')
    expect(formatShortDate(saturdaySample, 'en')).toBe('Nov 21')
  })
})
