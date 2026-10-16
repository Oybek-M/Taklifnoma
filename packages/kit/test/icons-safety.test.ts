import { describe, expect, it } from 'vitest'
import { ICONS, type IconName } from '../src/render/icons.js'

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

const REQUIRED_ICONS: IconName[] = [
  'phone',
  'calendar',
  'map-pin',
  'telegram',
  'whatsapp',
  'link',
  'copy',
  'qr',
]

describe('icons safety & standards', () => {
  it('contains all required icon names', () => {
    expect(Object.keys(ICONS).sort()).toEqual([...REQUIRED_ICONS].sort())
  })

  for (const [name, svg] of Object.entries(ICONS)) {
    describe(`icon: ${name}`, () => {
      it('is a small self-contained svg using viewBox 0 0 24 24', () => {
        expect(svg.startsWith('<svg')).toBe(true)
        expect(svg.endsWith('</svg>')).toBe(true)
        expect(svg).toContain('viewBox="0 0 24 24"')
        expect(svg.length).toBeLessThanOrEqual(600)
      })

      it('uses currentColor for stroke or fill', () => {
        expect(svg).toContain('currentColor')
      })

      it('contains no active or unsafe content', () => {
        for (const pattern of FORBIDDEN) {
          expect(svg, String(pattern)).not.toMatch(pattern)
        }
      })

      it('has no hardcoded color values', () => {
        expect(svg).not.toMatch(/#[0-9a-f]{3,8}\b/i)
        expect(svg).not.toMatch(/\b(fill|stroke)="(?!currentColor|none)/)
      })
    })
  }
})
