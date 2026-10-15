import { describe, expect, it } from 'vitest'
import { MONTHS, WEEKDAYS } from './tables.js'

describe('Datetime Tables', () => {
  it('MONTHS has 12 months for each locale', () => {
    for (const locale of ['uz-Latn', 'uz-Cyrl', 'ru', 'en'] as const) {
      expect(MONTHS[locale]).toHaveLength(12)
    }
    expect(MONTHS['uz-Latn'][0]).toBe('yanvar')
    expect(MONTHS['uz-Cyrl'][0]).toBe('январь')
    expect(MONTHS.ru[0]).toBe('января') // Genitive
    expect(MONTHS.en[0]).toBe('January')
  })

  it('WEEKDAYS has 7 weekdays starting from Monday for each locale', () => {
    for (const locale of ['uz-Latn', 'uz-Cyrl', 'ru', 'en'] as const) {
      expect(WEEKDAYS[locale]).toHaveLength(7)
    }
    expect(WEEKDAYS['uz-Latn'][0]).toBe('dushanba')
    expect(WEEKDAYS['uz-Cyrl'][0]).toBe('душанба')
    expect(WEEKDAYS.ru[0]).toBe('понедельник')
    expect(WEEKDAYS.en[0]).toBe('Monday')
  })
})
