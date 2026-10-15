import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import Ajv2020 from 'ajv/dist/2020.js'
import addFormats from 'ajv-formats'
import { describe, expect, it } from 'vitest'
import { type ValidateContext, validateDocument } from '../src/document/validate.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const kitRoot = path.resolve(__dirname, '..')

const schema = JSON.parse(
  fs.readFileSync(path.join(kitRoot, 'schema/invitation-document.v1.schema.json'), 'utf-8'),
)

const ajv = new (Ajv2020 as unknown as new (opts: unknown) => Ajv2020)({ strict: true });
(addFormats as unknown as (ajv: Ajv2020) => void)(ajv)
const validateAjv = ajv.compile(schema)

const testCtx: ValidateContext = {
  knownFonts: new Set(['playfair', 'inter', 'cormorant-garamond', 'montserrat', 'alex-brush']),
  knownPresets: new Set(['classic-gold', 'emerald-luxury']),
  knownOrnaments: new Set(['oriental-flourish']),
}

const invalidDir = path.join(kitRoot, 'test/invalid')
const invalidFiles = fs
  .readdirSync(invalidDir)
  .filter(f => f.endsWith('.json'))
  .sort()

describe('Invalid Documents', () => {
  for (const file of invalidFiles) {
    it(`rejects ${file} with expected codes`, () => {
      const content = JSON.parse(fs.readFileSync(path.join(invalidDir, file), 'utf-8'))
      const expectedCodes: string[] = content.expect
      const res = validateDocument(content.doc, testCtx)

      expect(res.ok).toBe(false)
      const actualCodes = res.issues.map(i => i.code)

      for (const expected of expectedCodes) {
        expect(actualCodes).toContain(expected)
      }

      // Parity check: Every invalid file whose expect is only DOC_SCHEMA must also be rejected by Ajv
      if (expectedCodes.length === 1 && expectedCodes[0] === 'DOC_SCHEMA') {
        const ajvValid = validateAjv(content.doc)
        expect(ajvValid).toBe(false)
      }
    })
  }
})
