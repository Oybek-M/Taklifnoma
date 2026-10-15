import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import Ajv2020 from 'ajv/dist/2020.js'
import addFormats from 'ajv-formats'
import { describe, expect, it } from 'vitest'
import { validateDocument } from '../src/document/validate.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const kitRoot = path.resolve(__dirname, '..')

const schema = JSON.parse(
  fs.readFileSync(path.join(kitRoot, 'schema/invitation-document.v1.schema.json'), 'utf-8'),
)

const ajv = new (Ajv2020 as unknown as new (opts: unknown) => Ajv2020)({ strict: true });
(addFormats as unknown as (ajv: Ajv2020) => void)(ajv)
const validateAjv = ajv.compile(schema)

describe('Golden Documents', () => {
  const minDoc = JSON.parse(
    fs.readFileSync(path.join(kitRoot, 'test/golden/v1-minimal.json'), 'utf-8'),
  )
  const fullDoc = JSON.parse(
    fs.readFileSync(path.join(kitRoot, 'test/golden/v1-full.json'), 'utf-8'),
  )

  it('v1-minimal passes validateDocument with zero errors', () => {
    const res = validateDocument(minDoc)
    expect(res.ok).toBe(true)
    if (res.ok) {
      expect(res.issues.filter(i => i.severity === 'error')).toEqual([])
    }
  })

  it('v1-minimal validates against JSON Schema with Ajv', () => {
    const valid = validateAjv(minDoc)
    expect(validateAjv.errors).toBeNull()
    expect(valid).toBe(true)
  })

  it('v1-full passes validateDocument with zero errors', () => {
    const res = validateDocument(fullDoc, {
      knownFonts: new Set(['cormorant-garamond', 'montserrat', 'alex-brush']),
      knownPresets: new Set(['emerald-luxury']),
      knownOrnaments: new Set(['oriental-flourish']),
    })
    expect(res.ok).toBe(true)
    if (res.ok) {
      expect(res.issues.filter(i => i.severity === 'error')).toEqual([])
    }
  })

  it('v1-full validates against JSON Schema with Ajv', () => {
    const valid = validateAjv(fullDoc)
    expect(validateAjv.errors).toBeNull()
    expect(valid).toBe(true)
  })
})
