import * as fs from 'node:fs'
import { createRequire } from 'node:module'
import * as path from 'node:path'
import { fileURLToPath } from 'node:url'
import { FONT_REGISTRY, FONT_SUBSETS } from '../src/theme/fonts.js'

const __filename = fileURLToPath(import.meta.url)
const require = createRequire(import.meta.url)

export interface CopyFontsResult {
  copied: number
  skipped: number
  bytes: number
  bytesById: Record<string, number>
}

/**
 * Copies the registry's woff2 files to `<targetDir>/<id>/<weight>-<subset>.woff2`.
 * Files that already exist with the same size are left alone, so reruns are cheap.
 */
export function copyFonts(targetDir: string): CopyFontsResult {
  const result: CopyFontsResult = { copied: 0, skipped: 0, bytes: 0, bytesById: {} }

  for (const font of FONT_REGISTRY) {
    const pkgDir = path.dirname(require.resolve(`${font.pkg}/package.json`))
    const pkgName = font.pkg.split('/')[1]!
    const outDir = path.join(targetDir, font.id)
    fs.mkdirSync(outDir, { recursive: true })
    result.bytesById[font.id] = 0

    for (const weight of font.weights) {
      for (const subset of FONT_SUBSETS) {
        const source = path.join(pkgDir, 'files', `${pkgName}-${subset}-${weight}-normal.woff2`)
        const target = path.join(outDir, `${weight}-${subset}.woff2`)
        const size = fs.statSync(source).size

        if (fs.existsSync(target) && fs.statSync(target).size === size) {
          result.skipped++
        }
        else {
          fs.copyFileSync(source, target)
          result.copied++
        }
        result.bytes += size
        result.bytesById[font.id] += size
      }
    }
  }

  return result
}

if (process.argv[1] === __filename) {
  const targetArg = process.argv[2]
  if (!targetArg) {
    console.error('usage: tsx scripts/copy-fonts.ts <targetDir>')
    process.exit(1)
  }
  const targetDir = path.resolve(targetArg)
  const result = copyFonts(targetDir)
  console.log(
    `Fonts: ${result.copied} copied, ${result.skipped} unchanged, ${(result.bytes / 1024).toFixed(0)} KiB in ${targetDir}`,
  )
}
