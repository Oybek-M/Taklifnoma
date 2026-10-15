import { describe, expect, it } from 'vitest'
import { APOSTROPHES, normalizeApostrophes, suggestOkinaFix } from './apostrophe.js'

describe('Apostrophe Utilities', () => {
  it('APOSTROPHES contains all expected apostrophe variants', () => {
    expect(APOSTROPHES).toEqual(['\'', '‘', '’', 'ʻ', 'ʼ', '`', '´'])
  })

  it('normalizeApostrophes replaces all variants with U+0027', () => {
    for (const char of APOSTROPHES) {
      expect(normalizeApostrophes(`so${char}z`)).toBe('so\'z')
    }
    expect(normalizeApostrophes('o‘g‘iloy ma’no yo`ldosh')).toBe('o\'g\'iloy ma\'no yo\'ldosh')
  })

  it('suggestOkinaFix correctly distinguishes oʻ/gʻ from tutuq belgisi', () => {
    expect(suggestOkinaFix('O\'g\'iloy')).toBe('Oʻgʻiloy')
    expect(suggestOkinaFix('o\'g\'iloy')).toBe('oʻgʻiloy')
    expect(suggestOkinaFix('G\'ulom')).toBe('Gʻulom')
    expect(suggestOkinaFix('Yo\'ldosh')).toBe('Yoʻldosh')
    expect(suggestOkinaFix('Ma\'mura')).toBe('Maʼmura')
    expect(suggestOkinaFix('Ma’mura')).toBe('Maʼmura')
    expect(suggestOkinaFix('Maʻmura')).toBe('Maʼmura')
    expect(suggestOkinaFix('Is\'hoq')).toBe('Isʼhoq')
    expect(suggestOkinaFix('Ne\'mat')).toBe('Neʼmat')
    expect(suggestOkinaFix('Ra\'no')).toBe('Raʼno')
  })
})
