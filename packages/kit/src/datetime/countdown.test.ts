import { describe, expect, it } from 'vitest'
import { getCountdown } from './countdown.js'

describe('getCountdown', () => {
  const target = '2026-11-21T18:00:00+05:00'
  const targetMs = Date.parse(target)

  it('calculates exact remaining days, hours, minutes, seconds', () => {
    // 2 days, 3 hours, 4 minutes, 5 seconds before target
    const diffMs = ((((2 * 24 + 3) * 60 + 4) * 60) + 5) * 1000
    const nowMs = targetMs - diffMs

    const res = getCountdown(target, nowMs)
    expect(res).toEqual({
      days: 2,
      hours: 3,
      minutes: 4,
      seconds: 5,
      done: false,
    })
  })

  it('returns all zeros and done: true when nowMs equals target', () => {
    const res = getCountdown(target, targetMs)
    expect(res).toEqual({
      days: 0,
      hours: 0,
      minutes: 0,
      seconds: 0,
      done: true,
    })
  })

  it('returns all zeros and done: true when nowMs is after target', () => {
    const res = getCountdown(target, targetMs + 100000)
    expect(res).toEqual({
      days: 0,
      hours: 0,
      minutes: 0,
      seconds: 0,
      done: true,
    })
  })

  it('throws on invalid target date', () => {
    expect(() => getCountdown('invalid-date', 1000)).toThrow()
  })
})
