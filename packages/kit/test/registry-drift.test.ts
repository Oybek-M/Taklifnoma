import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { generateRegistry, serializeRegistry } from '../scripts/export-registry.js'

const __dirname = path.dirname(fileURLToPath(import.meta.url))
const kitRoot = path.resolve(__dirname, '..')

describe('registry drift', () => {
  it('committed registry.v1.json matches the in-memory registry', () => {
    const committedPath = path.join(kitRoot, 'schema/registry.v1.json')
    expect(fs.existsSync(committedPath)).toBe(true)

    const committedRaw = fs.readFileSync(committedPath, 'utf-8')
    if (committedRaw !== serializeRegistry(generateRegistry())) {
      throw new Error(
        'Committed schema/registry.v1.json is out of date. run: pnpm --filter @taklifnoma/kit registry:export',
      )
    }
  })
})
