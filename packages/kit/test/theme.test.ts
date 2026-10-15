import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { validateDocument } from '../src/document/validate.js'
import { Theme } from '../src/schema/theme.js'
import { contrastRatio } from '../src/theme/contrast.js'
import { FONT_REGISTRY } from '../src/theme/fonts.js'
import { getValidateContext, KNOWN_FONTS, KNOWN_ORNAMENTS, KNOWN_PRESETS } from '../src/theme/known.js'
import { createThemeFromPreset, getPreset, PRESETS } from '../src/theme/presets.js'
import { cssVarsToStyle, themeToCssVars } from '../src/theme/tokens.js'

const __dirname = path.dirname(fileURLToPath(import.meta.url))
const golden = JSON.parse(
  fs.readFileSync(path.join(__dirname, 'golden/v1-full.json'), 'utf-8'),
) as { theme: unknown }

describe('contrastRatio', () => {
  it('matches the WCAG reference values', () => {
    expect(contrastRatio('#000000', '#FFFFFF')).toBeCloseTo(21, 5)
    expect(contrastRatio('#FFFFFF', '#FFFFFF')).toBeCloseTo(1, 5)
    expect(contrastRatio('#777777', '#FFFFFF')).toBeCloseTo(4.48, 2)
  })

  it('is symmetric and case-insensitive', () => {
    expect(contrastRatio('#8c6a2b', '#ffffff')).toBeCloseTo(contrastRatio('#FFFFFF', '#8C6A2B'), 10)
  })

  it('rejects malformed colors', () => {
    expect(() => contrastRatio('red', '#FFFFFF')).toThrow()
  })
})

describe('presets', () => {
  it('has the four presets in order', () => {
    expect(PRESETS.map(p => p.id)).toEqual(['oltin-islimi', 'rishton-zangori', 'anor', 'zamonaviy'])
  })

  for (const preset of PRESETS) {
    describe(preset.id, () => {
      const { colors } = preset.theme

      it('has a matching theme.preset and a schema-valid theme', () => {
        expect(preset.theme.preset).toBe(preset.id)
        expect(Theme.safeParse(preset.theme).success).toBe(true)
      })

      it('has labels in all four locales', () => {
        for (const locale of ['uz-Latn', 'uz-Cyrl', 'ru', 'en'] as const) {
          expect(preset.label[locale]?.length).toBeGreaterThan(0)
        }
      })

      it('meets the contrast targets', () => {
        expect(contrastRatio(colors.text, colors.bg)).toBeGreaterThanOrEqual(7)
        expect(contrastRatio(colors.text, colors.surface)).toBeGreaterThanOrEqual(7)
        expect(contrastRatio(colors.muted, colors.bg)).toBeGreaterThanOrEqual(4.5)
        expect(contrastRatio(colors.onPrimary, colors.primary)).toBeGreaterThanOrEqual(4.5)
      })

      it('uses only registered fonts and ornaments', () => {
        expect(KNOWN_FONTS.has(preset.theme.fonts.display)).toBe(true)
        expect(KNOWN_FONTS.has(preset.theme.fonts.body)).toBe(true)
        if (preset.theme.ornament) {
          expect(KNOWN_ORNAMENTS.has(preset.theme.ornament)).toBe(true)
        }
      })

      it('passes validateDocument inside the golden full document', () => {
        const doc = { ...golden, theme: preset.theme }
        const res = validateDocument(doc, getValidateContext())
        expect(res.ok, JSON.stringify(res.issues)).toBe(true)
      })
    })
  }

  it('getPreset and createThemeFromPreset', () => {
    expect(getPreset('anor')?.id).toBe('anor')
    expect(getPreset('nope')).toBeUndefined()
    expect(createThemeFromPreset('nope')).toBeUndefined()

    const theme = createThemeFromPreset('anor')!
    expect(theme).toEqual(getPreset('anor')!.theme)
    theme.colors.bg = '#000000'
    expect(getPreset('anor')!.theme.colors.bg).toBe('#FFF8F0')
  })

  it('known sets are built from the registries', () => {
    expect([...KNOWN_PRESETS].sort()).toEqual(PRESETS.map(p => p.id).sort())
    expect([...KNOWN_FONTS].sort()).toEqual(FONT_REGISTRY.map(f => f.id).sort())
    expect([...KNOWN_ORNAMENTS].sort()).toEqual(['girih-1', 'islimi-1'])
  })
})

describe('themeToCssVars', () => {
  const anor = createThemeFromPreset('anor')!

  it('returns exactly the documented keys', () => {
    expect(Object.keys(themeToCssVars(anor)).sort()).toEqual([
      '--tk-color-bg',
      '--tk-color-muted',
      '--tk-color-on-primary',
      '--tk-color-primary',
      '--tk-color-surface',
      '--tk-color-text',
      '--tk-font-body',
      '--tk-font-display',
      '--tk-font-script',
      '--tk-motion-distance',
      '--tk-motion-duration',
      '--tk-radius',
      '--tk-space',
      '--tk-text-1',
      '--tk-text-2',
      '--tk-text-3',
      '--tk-text-4',
      '--tk-text-5',
      '--tk-text-base',
      '--tk-text-ratio',
    ])
  })

  it('maps colors, fonts, scale and motion', () => {
    const vars = themeToCssVars(anor)
    expect(vars['--tk-color-primary']).toBe('#8E1B2C')
    expect(vars['--tk-font-display']).toBe('\'EB Garamond\', serif')
    expect(vars['--tk-font-body']).toBe('\'Inter\', sans-serif')
    expect(vars['--tk-text-base']).toBe('1rem')
    expect(vars['--tk-text-ratio']).toBe('1.2')
    expect(vars['--tk-space']).toBe('1.375rem')
    expect(vars['--tk-radius']).toBe('12px')
    expect(vars['--tk-motion-duration']).toBe('600ms')
    expect(vars['--tk-motion-distance']).toBe('12px')
  })

  it('falls back to the display font when no script font is set', () => {
    const vars = themeToCssVars(anor)
    expect(vars['--tk-font-script']).toBe(vars['--tk-font-display'])
  })

  it('uses the script font when set', () => {
    const vars = themeToCssVars({ ...anor, fonts: { ...anor.fonts, script: 'lora' } })
    expect(vars['--tk-font-script']).toBe('\'Lora\', serif')
  })

  it('computes the type scale from the base size', () => {
    const vars = themeToCssVars({ ...anor, scale: { ...anor.scale, type: 'sm' } })
    expect(vars['--tk-text-base']).toBe('0.9375rem')
    expect(vars['--tk-text-1']).toBe('0.938rem')
    expect(vars['--tk-text-2']).toBe('1.125rem')
    expect(vars['--tk-text-5']).toBe('1.944rem')
  })

  it('maps every spacing, radius and motion value', () => {
    const base = createThemeFromPreset('zamonaviy')!
    const space = (s: 'sm' | 'md' | 'lg') =>
      themeToCssVars({ ...base, scale: { ...base.scale, space: s } })['--tk-space']
    expect([space('sm'), space('md'), space('lg')]).toEqual(['0.75rem', '1rem', '1.375rem'])

    const radius = (r: 'none' | 'sm' | 'md' | 'lg') =>
      themeToCssVars({ ...base, scale: { ...base.scale, radius: r } })['--tk-radius']
    expect([radius('none'), radius('sm'), radius('md'), radius('lg')]).toEqual(['0', '6px', '12px', '20px'])

    const motion = (m: 'off' | 'gentle' | 'lively') => {
      const vars = themeToCssVars({ ...base, motion: m })
      return [vars['--tk-motion-duration'], vars['--tk-motion-distance']]
    }
    expect(motion('off')).toEqual(['0ms', '0px'])
    expect(motion('gentle')).toEqual(['600ms', '12px'])
    expect(motion('lively')).toEqual(['400ms', '24px'])
  })
})

describe('cssVarsToStyle', () => {
  it('sorts keys and joins declarations', () => {
    expect(cssVarsToStyle({ '--c': 'd', '--a': 'b' })).toBe('--a: b; --c: d')
  })

  it('returns an empty string for no variables', () => {
    expect(cssVarsToStyle({})).toBe('')
  })
})
