import { describe, expect, it } from 'vitest'
import { toTashkentParts } from './tashkent.js'

describe('toTashkentParts', () => {
  it('correctly handles 2026-11-21T18:00:00+05:00', () => {
    const parts = toTashkentParts('2026-11-21T18:00:00+05:00')
    expect(parts).toEqual({
      year: 2026,
      month: 11,
      day: 21,
      hour: 18,
      minute: 0,
      weekday: 5, // Saturday (0=Monday, 5=Saturday)
    })
  })

  it('correctly handles 2026-11-21T01:30:00+00:00 (06:30 same day in Tashkent)', () => {
    const parts = toTashkentParts('2026-11-21T01:30:00+00:00')
    expect(parts).toEqual({
      year: 2026,
      month: 11,
      day: 21,
      hour: 6,
      minute: 30,
      weekday: 5,
    })
  })

  it('correctly handles 2026-11-20T21:00:00+00:00 (02:00 next day in Tashkent)', () => {
    const parts = toTashkentParts('2026-11-20T21:00:00+00:00')
    expect(parts).toEqual({
      year: 2026,
      month: 11,
      day: 21,
      hour: 2,
      minute: 0,
      weekday: 5,
    })
  })

  it('handles 1 January and 31 December', () => {
    const jan1 = toTashkentParts('2026-01-01T00:00:00+05:00')
    expect(jan1.month).toBe(1)
    expect(jan1.day).toBe(1)

    const dec31 = toTashkentParts('2026-12-31T23:59:00+05:00')
    expect(dec31.month).toBe(12)
    expect(dec31.day).toBe(31)
  })

  it('handles leap day 2028-02-29', () => {
    const leap = toTashkentParts('2028-02-29T12:00:00+05:00')
    expect(leap.year).toBe(2028)
    expect(leap.month).toBe(2)
    expect(leap.day).toBe(29)
  })

  it('throws on invalid ISO string', () => {
    expect(() => toTashkentParts('not-a-date')).toThrow()
  })
})
