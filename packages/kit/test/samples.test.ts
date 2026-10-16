import { describe, expect, it } from 'vitest'
import { validateDocument } from '../src/document/validate.js'
import { SAMPLE_NAHOR, samplesForPreset } from '../src/samples/nahor.js'
import { getValidateContext, KNOWN_PRESETS } from '../src/theme/known.js'

describe('samples', () => {
  it('SAMPLE_NAHOR passes validateDocument', () => {
    const res = validateDocument(SAMPLE_NAHOR, getValidateContext())
    expect(res.ok, JSON.stringify(res.issues)).toBe(true)
  })

  for (const presetId of KNOWN_PRESETS) {
    it(`samplesForPreset('${presetId}') passes validateDocument`, () => {
      const doc = samplesForPreset(presetId)
      expect(doc.theme.preset).toBe(presetId)
      const res = validateDocument(doc, getValidateContext())
      expect(res.ok, JSON.stringify(res.issues)).toBe(true)
    })
  }

  it('rejects unknown presetId', () => {
    expect(() => samplesForPreset('unknown-preset-id')).toThrow()
  })
})
