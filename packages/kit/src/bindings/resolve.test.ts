import { describe, expect, it } from 'vitest'
import fullDocJson from '../../test/golden/v1-full.json' with { type: 'json' }
import { filterForAudience } from '../document/audience.js'
import type { InvitationDocument, Locale } from '../schema/index.js'
import { resolveText } from './resolve.js'

const fullDoc = fullDocJson as unknown as InvitationDocument

describe('resolveText', () => {
  const locales: Locale[] = ['uz-Latn', 'uz-Cyrl', 'ru']

  it('resolves guest name when given across all locales', () => {
    const text = {
      'uz-Latn': 'Hurmatli {guest}!',
      'uz-Cyrl': 'Ҳурматли {guest}!',
      'ru': 'Уважаемый(ая) {guest}!',
    }
    for (const locale of locales) {
      const res = resolveText(text, { doc: fullDoc, locale, guestName: 'Alisher' })
      expect(res).toContain('Alisher')
    }
  })

  it('falls back to GUEST_FALLBACK when guest name is missing', () => {
    const text = {
      'uz-Latn': 'Salom {guest}!',
      'uz-Cyrl': 'Салом {guest}!',
      'ru': 'Привет {guest}!',
    }
    expect(resolveText(text, { doc: fullDoc, locale: 'uz-Latn' })).toBe('Salom aziz mehmon!')
    expect(resolveText(text, { doc: fullDoc, locale: 'uz-Cyrl' })).toBe('Салом азиз меҳмон!')
    expect(resolveText(text, { doc: fullDoc, locale: 'ru' })).toBe('Привет дорогой гость!')
  })

  it('resolves people, hosts, and event title', () => {
    const text = {
      'uz-Latn': '{event.title}: {people.groom} va {people.bride}, {hosts.groom} nomidan',
    }
    const res = resolveText(text, { doc: fullDoc, locale: 'uz-Latn' })
    expect(res).toBe('Anvar va Laylo nikoh to\'yi: Anvar va Laylo, Karimovlar xonadoni nomidan')
  })

  it('resolves part properties and all date formats', () => {
    const sample = {
      'uz-Latn':
        '{part.kechki.label} at {part.kechki.venue} ({part.kechki.address}). '
        + 'Default: {part.kechki.start}. Date: {part.kechki.start|date}. '
        + 'Time: {part.kechki.start|time}. Weekday: {part.kechki.start|weekday}. '
        + 'End: {part.kechki.end|time}. General date: {date}.',
    }
    const res = resolveText(sample, { doc: fullDoc, locale: 'uz-Latn' })
    expect(res).toContain('To\'y oqshomi at Yulduz saroyi')
    expect(res).toContain('Default: 25-oktabr, 2026-yil, yakshanba, 18:00')
    expect(res).toContain('Date: 25-oktabr, 2026-yil, yakshanba')
    expect(res).toContain('Time: 18:00')
    expect(res).toContain('Weekday: yakshanba')
    expect(res).toContain('End: 23:00')
    expect(res).toContain('General date: 25-oktabr, 2026-yil, yakshanba')
  })

  it('resolves unknown or hidden parts to empty string', () => {
    const filtered = filterForAudience(fullDoc, ['kechki'])
    const text = {
      'uz-Latn': 'Nahor: [{part.nahor.label}], Kechki: [{part.kechki.label}]',
    }
    const res = resolveText(text, { doc: filtered, locale: 'uz-Latn' })
    expect(res).toBe('Nahor: [], Kechki: [To\'y oqshomi]')
  })

  it('leaves malformed bindings unchanged and does not throw', () => {
    const text = {
      'uz-Latn': 'Salom {not.a.valid.binding} va {broken',
    }
    const res = resolveText(text, { doc: fullDoc, locale: 'uz-Latn' })
    expect(res).toBe('Salom {not.a.valid.binding} va {broken')
  })
})
