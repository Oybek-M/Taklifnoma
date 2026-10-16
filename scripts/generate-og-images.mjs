import * as fs from 'node:fs'
import * as path from 'node:path'
import { renderOgImage } from '../apps/public/server/utils/og-renderer.js'

const scriptsDir = import.meta.dirname
const codeDir = path.resolve(scriptsDir, '..')
const ogDir = path.join(codeDir, 'apps', 'public', 'public', 'og')

fs.mkdirSync(ogDir, { recursive: true })

// Remove old sample-preset images
const oldPresets = ['oltin-islimi.jpg', 'rishton-zangori.jpg', 'anor.jpg', 'zamonaviy.jpg']
for (const file of oldPresets) {
  const p = path.join(ogDir, file)
  if (fs.existsSync(p)) {
    fs.unlinkSync(p)
    console.log(`Deleted deprecated sample OG image: ${file}`)
  }
}

async function generate() {
  console.log('Generating generic brand OG image (1200x630 default.jpg)...')
  const buf = await renderOgImage(null, { generic: true })

  const outPath = path.join(ogDir, 'default.jpg')
  fs.writeFileSync(outPath, buf)

  const kb = (buf.length / 1024).toFixed(1)
  console.log(`Generated generic OG image: ${outPath} (${kb} KB)`)
  if (buf.length > 200 * 1024) {
    throw new Error(`Generic OG image exceeds 200 KB (${kb} KB)`)
  }
}

generate().catch((err) => {
  console.error('Failed to generate generic OG image:', err)
  process.exit(1)
})
