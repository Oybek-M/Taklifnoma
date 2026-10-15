import { describe, expect, it } from 'vitest'
import { GUEST_FALLBACK, pickText } from './localize.js'

describe('Localize Utilities', () => {
  it('GUEST_FALLBACK has exact values per locale', () => {
    expect(GUEST_FALLBACK['uz-Latn']).toBe('aziz mehmon')
    expect(GUEST_FALLBACK['uz-Cyrl']).toBe('азиз меҳмон')
    expect(GUEST_FALLBACK.ru).toBe('дорогой гость')
    expect(GUEST_FALLBACK.en).toBe('dear guest')
  })

  it('pickText returns exact locale match if non-empty', () => {
    const text = { 'uz-Latn': 'Salom', 'ru': 'Привет' }
    expect(pickText(text, 'uz-Latn', 'en')).toBe('Salom')
    expect(pickText(text, 'ru', 'en')).toBe('Привет')
  })

  it('pickText transliterates for uz-Cyrl if uz-Latn is present', () => {
    const text = { 'uz-Latn': 'Nikoh toʻyi' }
    expect(pickText(text, 'uz-Cyrl', 'en')).toBe('Никоҳ тўйи')
  })

  it('pickText transliterates for uz-Latn if uz-Cyrl is present', () => {
    const text = { 'uz-Cyrl': 'Никоҳ тўйи' }
    expect(pickText(text, 'uz-Latn', 'en')).toBe('Nikoh toʻyi')
  })

  it('pickText falls back to defaultLocale', () => {
    const text = { en: 'Welcome' }
    expect(pickText(text, 'ru', 'en')).toBe('Welcome')
  })

  it('pickText falls back to first non-empty in search order', () => {
    const text = { en: 'Hello' }
    expect(pickText(text, 'ru', 'uz-Latn')).toBe('Hello')
  })

  it('pickText returns empty string if undefined or empty', () => {
    expect(pickText(undefined, 'uz-Latn', 'uz-Latn')).toBe('')
    expect(pickText({}, 'uz-Latn', 'uz-Latn')).toBe('')
    expect(pickText({ 'uz-Latn': '   ' }, 'uz-Latn', 'uz-Latn')).toBe('')
  })
})
