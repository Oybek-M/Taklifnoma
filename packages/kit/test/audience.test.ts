import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { AudienceEmptyError, filterForAudience } from '../src/document/audience.js'
import { validateDocument } from '../src/document/validate.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const kitRoot = path.resolve(__dirname, '..')

const audienceDir = path.join(kitRoot, 'test/fixtures/audience')
const audienceFiles = fs.readdirSync(audienceDir).filter(f => f.endsWith('.json'))

const fullDoc = JSON.parse(
  fs.readFileSync(path.join(kitRoot, 'test/golden/v1-full.json'), 'utf-8'),
)

const testCtx = {
  knownFonts: new Set(['cormorant-garamond', 'montserrat', 'alex-brush']),
  knownPresets: new Set(['emerald-luxury']),
  knownOrnaments: new Set(['oriental-flourish']),
}

describe('Audience Filter', () => {
  for (const file of audienceFiles) {
    it(`fixture ${file} matches expected and passes validateDocument`, () => {
      const fixture = JSON.parse(fs.readFileSync(path.join(audienceDir, file), 'utf-8'))
      const inputCopy = structuredClone(fullDoc)

      const result = filterForAudience(fullDoc, fixture.visiblePartIds)

      // Purity check: input is not mutated
      expect(fullDoc).toEqual(inputCopy)

      // Match expected fixture
      expect(result).toEqual(fixture.expected)

      // Validation check: output passes validateDocument with no errors
      const res = validateDocument(result, testCtx)
      expect(res.ok).toBe(true)
      if (res.ok) {
        expect(res.issues.filter(i => i.severity === 'error')).toEqual([])
      }
    })
  }

  it('throws AudienceEmptyError when visiblePartIds is empty', () => {
    expect(() => filterForAudience(fullDoc, [])).toThrow(AudienceEmptyError)
  })

  it('throws AudienceEmptyError when all visiblePartIds are unknown', () => {
    expect(() => filterForAudience(fullDoc, ['unknown-part-1', 'unknown-part-2'])).toThrow(
      AudienceEmptyError,
    )
  })
})
