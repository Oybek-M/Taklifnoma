import * as fs from 'node:fs'
import * as path from 'node:path'
import { fileURLToPath } from 'node:url'
import { KNOWN_FONTS, KNOWN_ORNAMENTS, KNOWN_PRESETS } from '../src/theme/known.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)

export interface RegistryExport {
  fonts: string[]
  presets: string[]
  ornaments: string[]
}

export function generateRegistry(): RegistryExport {
  return {
    fonts: [...KNOWN_FONTS].sort(),
    presets: [...KNOWN_PRESETS].sort(),
    ornaments: [...KNOWN_ORNAMENTS].sort(),
  }
}

export function serializeRegistry(registry: RegistryExport): string {
  return `${JSON.stringify(registry, null, 2)}\n`
}

if (process.argv[1] === __filename) {
  const outDir = path.resolve(__dirname, '../schema')
  fs.mkdirSync(outDir, { recursive: true })
  const outFile = path.join(outDir, 'registry.v1.json')
  fs.writeFileSync(outFile, serializeRegistry(generateRegistry()), 'utf-8')
  console.log(`Exported registry to ${outFile}`)
}
