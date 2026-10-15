import fs from 'node:fs'
import os from 'node:os'
import path from 'node:path'
import * as fontkit from 'fontkit'
import { afterAll, beforeAll, describe, expect, it } from 'vitest'
import { copyFonts } from '../scripts/copy-fonts.js'
import {
  FONT_REGISTRY,
  FONT_SUBSETS,
  FONT_UNICODE_RANGES,
  fontFaceCss,
  type FontCoverage,
} from '../src/theme/fonts.js'

interface FontkitFont {
  hasGlyphForCodePoint: (codePoint: number) => boolean
}

const range = (from: number, to: number): number[] =>
  Array.from({ length: to - from + 1 }, (_, i) => from + i)

const UZ_LATN_OKINA = [0x02BB, 0x02BC]
const UZ_CYRL = [...'ЎўҚқҒғҲҳ'].map(ch => ch.codePointAt(0)!)
const RU = [...range(0x0410, 0x044F), 0x0401, 0x0451]

let tmpDir: string

beforeAll(() => {
  tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'kit-fonts-'))
  copyFonts(tmpDir)
})

afterAll(() => {
  fs.rmSync(tmpDir, { recursive: true, force: true })
})

function measureCoverage(id: string, weight: number): FontCoverage {
  const fonts = FONT_SUBSETS.map((subset) => {
    const file = path.join(tmpDir, id, `${weight}-${subset}.woff2`)
    return fontkit.create(fs.readFileSync(file)) as unknown as FontkitFont
  })
  const has = (cp: number) => fonts.some(font => font.hasGlyphForCodePoint(cp))
  return {
    uzLatnOkina: UZ_LATN_OKINA.every(has),
    uzCyrl: UZ_CYRL.every(has),
    ru: RU.every(has),
  }
}

describe('font registry', () => {
  it('has the 7 expected families with unique ids', () => {
    expect(FONT_REGISTRY.map(f => f.id)).toEqual([
      'cormorant-garamond',
      'eb-garamond',
      'lora',
      'noto-serif',
      'montserrat',
      'noto-sans',
      'inter',
    ])
    expect(new Set(FONT_REGISTRY.map(f => f.id)).size).toBe(FONT_REGISTRY.length)
  })

  for (const font of FONT_REGISTRY) {
    it(`${font.id}: coverage flags equal the measured values for every weight`, () => {
      for (const weight of font.weights) {
        expect(measureCoverage(font.id, weight), `${font.id} ${weight}`).toEqual(font.coverage)
      }
    })
  }

  it('copyFonts is idempotent', () => {
    const second = copyFonts(tmpDir)
    expect(second.copied).toBe(0)
    expect(second.skipped).toBe(
      FONT_REGISTRY.reduce((sum, f) => sum + f.weights.length * FONT_SUBSETS.length, 0),
    )
  })
})

describe('fontFaceCss', () => {
  it('emits one rule per id x weight x subset', () => {
    const css = fontFaceCss(['lora', 'inter'], { baseUrl: '/fonts' })
    expect(css.match(/@font-face/g)).toHaveLength(2 * 2 * FONT_SUBSETS.length)
  })

  it('uses swap, the subset unicode-range and the expected URL', () => {
    const css = fontFaceCss(['cormorant-garamond'], { baseUrl: 'https://cdn.example/fonts/' })
    expect(css).toContain('font-display: swap;')
    expect(css).toContain('font-family: \'Cormorant Garamond\';')
    expect(css).toContain('url(https://cdn.example/fonts/cormorant-garamond/500-cyrillic-ext.woff2)')
    expect(css).toContain(`unicode-range: ${FONT_UNICODE_RANGES['cyrillic-ext']};`)
  })

  it('ignores unknown ids and duplicates', () => {
    expect(fontFaceCss(['nope'], { baseUrl: '/f' })).toBe('')
    const once = fontFaceCss(['lora'], { baseUrl: '/f' })
    expect(fontFaceCss(['lora', 'lora', 'nope'], { baseUrl: '/f' })).toBe(once)
  })
})
