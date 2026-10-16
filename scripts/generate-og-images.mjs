import * as fs from 'node:fs'
import * as path from 'node:path'
import { chromium } from 'playwright-core'
import { KNOWN_PRESETS } from '../packages/kit/src/theme/known.js'
import { ORNAMENTS } from '../packages/kit/src/theme/ornaments.js'
import { PRESETS } from '../packages/kit/src/theme/presets.js'

const scriptsDir = import.meta.dirname
const codeDir = path.resolve(scriptsDir, '..')
const ogDir = path.join(codeDir, 'apps', 'public', 'public', 'og')

fs.mkdirSync(ogDir, { recursive: true })

async function generate() {
  console.log('Launching browser to generate static per-preset OG images (1200x630 JPEG < 200KB)...')
  const browser = await chromium.launch({
    channel: 'msedge',
    headless: true,
  })

  try {
    const context = await browser.newContext({
      viewport: { width: 1200, height: 630 },
      deviceScaleFactor: 1,
    })

    for (const presetId of KNOWN_PRESETS) {
      const preset = PRESETS.find(p => p.id === presetId)
      if (!preset) continue

      const colors = preset.theme.colors
      const ornamentKey = preset.theme.ornament
      const ornamentSvg = ornamentKey && ORNAMENTS[ornamentKey] ? ORNAMENTS[ornamentKey].svg : ''

      const html = `<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8">
  <style>
    * { box-sizing: border-box; margin: 0; padding: 0; }
    body {
      width: 1200px;
      height: 630px;
      overflow: hidden;
      background-color: ${colors.bg};
      color: ${colors.text};
      font-family: system-ui, -apple-system, sans-serif;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      text-align: center;
      padding: 60px 80px;
      position: relative;
      border: 16px solid ${colors.primary};
    }
    .inner-frame {
      position: absolute;
      top: 24px;
      left: 24px;
      right: 24px;
      bottom: 24px;
      border: 2px solid ${colors.muted}40;
      pointer-events: none;
    }
    .badge {
      font-size: 26px;
      font-weight: 600;
      color: ${colors.primary};
      letter-spacing: 6px;
      text-transform: uppercase;
      margin-bottom: 24px;
    }
    .names {
      font-size: 68px;
      font-weight: 700;
      color: ${colors.text};
      line-height: 1.15;
      margin-bottom: 28px;
      max-width: 1000px;
    }
    .ornament {
      color: ${colors.primary};
      width: 320px;
      height: 40px;
      margin-bottom: 32px;
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .ornament svg {
      width: 100%;
      height: 100%;
    }
    .date {
      font-size: 34px;
      font-weight: 600;
      color: ${colors.text};
      margin-bottom: 12px;
    }
    .venue {
      font-size: 24px;
      color: ${colors.muted};
      max-width: 800px;
    }
  </style>
</head>
<body>
  <div class="inner-frame"></div>
  <div class="badge">Nikoh toʻyi</div>
  <div class="names">Jasur va Dilnoza</div>
  ${ornamentSvg ? `<div class="ornament">${ornamentSvg}</div>` : ''}
  <div class="date">25-oktabr, 2026-yil</div>
  <div class="venue">Mumtoz toʻyxonasi, Toshkent</div>
</body>
</html>`

      const page = await context.newPage()
      await page.setContent(html, { waitUntil: 'load' })

      const outPath = path.join(ogDir, `${presetId}.jpg`)
      await page.screenshot({
        path: outPath,
        type: 'jpeg',
        quality: 85,
      })

      const stat = fs.statSync(outPath)
      const kb = (stat.size / 1024).toFixed(1)
      console.log(`Generated OG image for preset "${presetId}": ${outPath} (${kb} KB)`)
      if (stat.size > 200 * 1024) {
        throw new Error(`OG image for ${presetId} exceeds 200 KB (${kb} KB)`)
      }

      await page.close()
    }

    await context.close()
    console.log('All static per-preset OG images successfully generated!')
  }
  finally {
    await browser.close()
  }
}

generate().catch(err => {
  console.error('Failed to generate OG images:', err)
  process.exit(1)
})
