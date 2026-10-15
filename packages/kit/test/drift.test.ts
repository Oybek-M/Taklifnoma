import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { generateInvitationDocumentJsonSchema } from '../scripts/export-json-schema.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const kitRoot = path.resolve(__dirname, '..')

describe('JSON Schema Drift Test', () => {
  it('committed schema matches generated schema', () => {
    const committedPath = path.join(kitRoot, 'schema/invitation-document.v1.schema.json')
    expect(fs.existsSync(committedPath)).toBe(true)

    const committedRaw = fs.readFileSync(committedPath, 'utf-8')
    const committedSchema = JSON.parse(committedRaw)
    const generatedSchema = generateInvitationDocumentJsonSchema()

    const expectedRaw = JSON.stringify(generatedSchema, null, 2) + '\n'

    if (committedRaw !== expectedRaw) {
      throw new Error(
        'Committed schema/invitation-document.v1.schema.json is out of date. run: pnpm --filter @taklifnoma/kit schema:export',
      )
    }

    expect(committedSchema).toEqual(generatedSchema)
  })
})
