import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { validateDocument } from '../src/document/validate.js'
import { MAX_DOC_BYTES } from '../src/schema/limits.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const kitRoot = path.resolve(__dirname, '..')

describe('Document Size Limit', () => {
  const minDoc = JSON.parse(
    fs.readFileSync(path.join(kitRoot, 'test/golden/v1-minimal.json'), 'utf-8'),
  )

  it('rejects oversized document with DOC_TOO_LARGE', () => {
    const oversizedDoc = structuredClone(minDoc)
    // Add extra padding to exceed MAX_DOC_BYTES (262,144 bytes)
    oversizedDoc.payload = 'a'.repeat(MAX_DOC_BYTES + 10)

    const serializedBytes = new TextEncoder().encode(JSON.stringify(oversizedDoc)).length
    expect(serializedBytes).toBeGreaterThan(MAX_DOC_BYTES)

    const res = validateDocument(oversizedDoc)
    expect(res.ok).toBe(false)
    expect(res.issues.some(i => i.code === 'DOC_TOO_LARGE')).toBe(true)
  })
})
