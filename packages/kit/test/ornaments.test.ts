import { describe, expect, it } from 'vitest'
import { ORNAMENTS } from '../src/theme/ornaments.js'

const FORBIDDEN = [
  /<script/i,
  /<style/i,
  /<image/i,
  /<foreignObject/i,
  /\son[a-z]+\s*=/i,
  /javascript:/i,
  /<use/i,
  /href\s*=/i,
]

describe('ornaments', () => {
  it('has islimi-1 and girih-1', () => {
    expect(Object.keys(ORNAMENTS).sort()).toEqual(['girih-1', 'islimi-1'])
  })

  for (const [id, ornament] of Object.entries(ORNAMENTS)) {
    describe(id, () => {
      it('is a small, self-contained svg using currentColor', () => {
        expect(ornament.svg.startsWith('<svg')).toBe(true)
        expect(ornament.svg).toContain('viewBox="0 0 240 32"')
        expect(ornament.svg).toContain('fill="currentColor"')
        expect(ornament.svg.length).toBeLessThanOrEqual(6 * 1024)
      })

      it('contains no active content', () => {
        for (const pattern of FORBIDDEN) {
          expect(ornament.svg, String(pattern)).not.toMatch(pattern)
        }
      })

      it('has no colors other than currentColor', () => {
        expect(ornament.svg).not.toMatch(/#[0-9a-f]{3,8}\b/i)
        expect(ornament.svg).not.toMatch(/\b(fill|stroke)="(?!currentColor)/)
      })

      it('has labels in all four locales', () => {
        for (const locale of ['uz-Latn', 'uz-Cyrl', 'ru', 'en'] as const) {
          expect(ornament.label[locale]?.length).toBeGreaterThan(0)
        }
      })
    })
  }
})
