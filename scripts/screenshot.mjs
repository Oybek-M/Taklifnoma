import * as http from 'node:http'
import { execSync, spawn } from 'node:child_process'
import * as fs from 'node:fs'
import * as path from 'node:path'
import { chromium } from 'playwright-core'

const PRESETS = ['oltin-islimi', 'rishton-zangori', 'anor', 'zamonaviy']
const PORT = 3000
const BASE_URL = `http://localhost:${PORT}`

const scriptsDir = import.meta.dirname
const codeDir = path.resolve(scriptsDir, '..')
const workspaceRoot = path.resolve(codeDir, '..')
const outDirT013 = path.join(workspaceRoot, 'tasks', 'reports', 'img', 'T-013')
const outDirT014 = path.join(workspaceRoot, 'tasks', 'reports', 'img', 'T-014')
const outDirT030 = path.join(workspaceRoot, 'tasks', 'reports', 'img', 'T-030')
const outDirT030a = path.join(workspaceRoot, 'tasks', 'reports', 'img', 'T-030a')

fs.mkdirSync(outDirT013, { recursive: true })
fs.mkdirSync(outDirT014, { recursive: true })
fs.mkdirSync(outDirT030, { recursive: true })
fs.mkdirSync(outDirT030a, { recursive: true })

async function isServerReady(url) {
  try {
    const res = await fetch(url)
    return res.status === 200
  }
  catch {
    return false
  }
}

async function waitForServer(url, timeoutMs = 45000) {
  const start = Date.now()
  while (Date.now() - start < timeoutMs) {
    if (await isServerReady(url)) {
      return true
    }
    await new Promise(r => setTimeout(r, 500))
  }
  return false
}

function stopServer(child) {
  if (!child || child.killed) return
  try {
    if (process.platform === 'win32') {
      execSync(`taskkill /pid ${child.pid} /T /F`, { stdio: 'ignore' })
    }
    else {
      child.kill('SIGTERM')
    }
  }
  catch {
    // Ignore errors on process kill
  }
}

async function assertRootOpacity(page) {
  const rootOpacity = await page.evaluate(() => {
    const root = document.querySelector('.tk-root')
    return root ? window.getComputedStyle(root).opacity : null
  })
  if (rootOpacity !== '1') {
    throw new Error(`Guard 1 failed: .tk-root opacity is "${rootOpacity}" (expected "1")`)
  }
}

async function assertCoverShot(page) {
  await assertRootOpacity(page)

  const coverCheck = await page.evaluate(() => {
    const btn = document.querySelector('.tk-cover-button, .tk-cover-btn')
    if (!btn) return { ok: false, reason: 'Cover button not found' }
    const rect = btn.getBoundingClientRect()
    const cs = window.getComputedStyle(btn)
    if (rect.width === 0 || rect.height === 0 || cs.visibility === 'hidden' || cs.display === 'none') {
      return { ok: false, reason: 'Cover button is not visible' }
    }

    const centerX = Math.floor(window.innerWidth / 2)
    const centerY = Math.floor(window.innerHeight / 2)
    const el = document.elementFromPoint(centerX, centerY)
    if (!el) return { ok: false, reason: 'No element at center point' }
    const card = el.closest('.tk-cover-card')
    if (!card) {
      return {
        ok: false,
        reason: `Center element is not inside .tk-cover-card (hit <${el.tagName.toLowerCase()} class="${el.className}"> at ${centerX},${centerY})`,
      }
    }

    // Seal collision check: seal bounding box must not intersect guest-name or names element
    const sealEl = document.querySelector('.tk-envelope-seal')
    if (sealEl && sealEl.offsetParent !== null) {
      const sealRect = sealEl.getBoundingClientRect()
      const guestEl = document.querySelector('.tk-cover-guest')
      const namesEl = document.querySelector('.tk-cover-names')

      const intersects = (r1, r2) => !(
        r1.right <= r2.left
        || r1.left >= r2.right
        || r1.bottom <= r2.top
        || r1.top >= r2.bottom
      )

      if (guestEl && guestEl.offsetParent !== null) {
        const guestRect = guestEl.getBoundingClientRect()
        if (intersects(sealRect, guestRect)) {
          return { ok: false, reason: 'Envelope seal intersects guest-name element (.tk-cover-guest)' }
        }
      }

      if (namesEl && namesEl.offsetParent !== null) {
        const namesRect = namesEl.getBoundingClientRect()
        if (intersects(sealRect, namesRect)) {
          return { ok: false, reason: 'Envelope seal intersects names element (.tk-cover-names)' }
        }
      }
    }

    return { ok: true }
  })

  if (!coverCheck.ok) {
    throw new Error(`Guard 2 failed: ${coverCheck.reason}`)
  }
}

async function assertFullShot(page) {
  await assertRootOpacity(page)

  // Scroll through the page in steps so every IntersectionObserver fires
  await page.evaluate(async () => {
    const totalHeight = document.body.scrollHeight
    const step = 200
    for (let y = 0; y < totalHeight; y += step) {
      window.scrollTo(0, y)
      await new Promise(r => setTimeout(r, 60))
    }
    window.scrollTo(0, totalHeight)
    await new Promise(r => setTimeout(r, 100))
    window.scrollTo(0, 0)
    await new Promise(r => setTimeout(r, 100))
  })

  // Wait for transitions to finish
  await page.waitForTimeout(600)

  // Assert that every .tk-section has computed opacity === '1' and height > 0
  const sectionCheck = await page.evaluate(() => {
    const sections = Array.from(document.querySelectorAll('.tk-section'))
    if (sections.length === 0) {
      return { ok: false, reason: 'No .tk-section elements found' }
    }
    for (let i = 0; i < sections.length; i++) {
      const s = sections[i]
      const cs = window.getComputedStyle(s)
      const rect = s.getBoundingClientRect()
      if (cs.opacity !== '1') {
        return { ok: false, reason: `Section #${i} (${s.className}) computed opacity is "${cs.opacity}"` }
      }
      if (rect.height <= 0) {
        return { ok: false, reason: `Section #${i} (${s.className}) computed height is ${rect.height}` }
      }
      if (s.scrollWidth > s.clientWidth) {
        return { ok: false, reason: `Section #${i} (${s.className}) overflows horizontally: scrollWidth (${s.scrollWidth}) > clientWidth (${s.clientWidth})` }
      }
    }
    return { ok: true, count: sections.length }
  })

  if (!sectionCheck.ok) {
    throw new Error(`Guard 3 failed: ${sectionCheck.reason}`)
  }
}

async function verifyAndSampleColors(page, filePath, fileName) {
  const buf = fs.readFileSync(filePath)
  const dataUrl = `data:image/png;base64,${buf.toString('base64')}`

  const runEval = async (targetPage) => {
    return targetPage.evaluate(async (url) => {
      return new Promise((resolve, reject) => {
        const img = new Image()
        img.onload = () => {
          const width = img.naturalWidth || img.width
          const height = img.naturalHeight || img.height
          const canvas = document.createElement('canvas')
          canvas.width = width
          canvas.height = height
          const ctx = canvas.getContext('2d', { willReadFrequently: true })
          ctx.drawImage(img, 0, 0)

          const grid = 32
          const colorSet = new Set()
          for (let gy = 0; gy < grid; gy++) {
            const y = Math.floor((gy + 0.5) * (height / grid))
            for (let gx = 0; gx < grid; gx++) {
              const x = Math.floor((gx + 0.5) * (width / grid))
              const [r, g, b, a] = ctx.getImageData(x, y, 1, 1).data
              colorSet.add(`${r},${g},${b},${a}`)
            }
          }
          resolve({ width, height, colors: colorSet.size })
        }
        img.onerror = () => reject(new Error('Failed to load image in canvas'))
        img.src = url
      })
    }, dataUrl)
  }

  let info
  try {
    info = await runEval(page)
  }
  catch (err) {
    if (err.message && err.message.includes('Execution context was destroyed')) {
      await page.waitForLoadState('load').catch(() => {})
      await page.waitForTimeout(600)
      info = await runEval(page)
    }
    else {
      throw err
    }
  }

  if (info.colors < 3) {
    throw new Error(`Guard 4 failed: ${fileName} is blank (only ${info.colors} distinct colors found in 32x32 grid)`)
  }

  console.log(`ok ${fileName} ${info.width}x${info.height} colors=${info.colors}`)
  return info
}

async function captureT014Screenshots(browser) {
  console.log('Processing T-014 RSVP and wishes screenshots (oltin-islimi, 390px)...')
  const context = await browser.newContext({
    viewport: { width: 390, height: 844 },
    deviceScaleFactor: 2,
  })

  // 1. The RSVP Form
  {
    console.log('Capturing rsvp-form.png...')
    const page = await context.newPage()
    await page.goto(`${BASE_URL}/__preview?preset=oltin-islimi&mode=public&nav=0&rsvp=form`, { waitUntil: 'load' })
    await page.waitForSelector('.tk-root.tk-js')
    const btn = page.locator('.tk-cover-button, .tk-cover-btn').first()
    await btn.waitFor({ state: 'visible' })
    await btn.click()
    await page.locator('.tk-cover-overlay').waitFor({ state: 'detached', timeout: 5000 })
    await page.waitForTimeout(400)

    const rsvpSection = page.locator('.tk-section:has(.tk-rsvp)').first()
    await rsvpSection.scrollIntoViewIfNeeded()
    await page.waitForSelector('.tk-rsvp-form')
    await page.waitForTimeout(600)

    const overflows = await rsvpSection.evaluate(el => el.scrollWidth > el.clientWidth)
    if (overflows) {
      throw new Error('Guard failed: RSVP section overflows horizontally (scrollWidth > clientWidth)')
    }

    const formFile = 'rsvp-form.png'
    const formPath = path.join(outDirT014, formFile)
    await rsvpSection.screenshot({ path: formPath })
    await verifyAndSampleColors(page, formPath, formFile)
    await page.close()
  }

  // 2. The RSVP Thank-you state
  {
    console.log('Capturing rsvp-thank-you.png...')
    const page = await context.newPage()
    await page.goto(`${BASE_URL}/__preview?preset=oltin-islimi&mode=public&nav=0&rsvp=thankyou`, { waitUntil: 'load' })
    await page.waitForSelector('.tk-root.tk-js')
    const btn = page.locator('.tk-cover-button, .tk-cover-btn').first()
    await btn.waitFor({ state: 'visible' })
    await btn.click()
    await page.locator('.tk-cover-overlay').waitFor({ state: 'detached', timeout: 5000 })
    await page.waitForTimeout(400)

    const rsvpSection = page.locator('.tk-section:has(.tk-rsvp)').first()
    await rsvpSection.scrollIntoViewIfNeeded()
    await page.waitForSelector('.tk-rsvp-submitted-card')
    await page.waitForTimeout(600)

    const overflows = await rsvpSection.evaluate(el => el.scrollWidth > el.clientWidth)
    if (overflows) {
      throw new Error('Guard failed: RSVP thank-you section overflows horizontally (scrollWidth > clientWidth)')
    }

    const thankyouFile = 'rsvp-thank-you.png'
    const thankyouPath = path.join(outDirT014, thankyouFile)
    await rsvpSection.screenshot({ path: thankyouPath })
    await verifyAndSampleColors(page, thankyouPath, thankyouFile)
    await page.close()
  }

  // 3. The RSVP Closed state
  {
    console.log('Capturing rsvp-closed.png...')
    const page = await context.newPage()
    await page.goto(`${BASE_URL}/__preview?preset=oltin-islimi&mode=public&nav=0&rsvp=closed`, { waitUntil: 'load' })
    await page.waitForSelector('.tk-root.tk-js')
    const btn = page.locator('.tk-cover-button, .tk-cover-btn').first()
    await btn.waitFor({ state: 'visible' })
    await btn.click()
    await page.locator('.tk-cover-overlay').waitFor({ state: 'detached', timeout: 5000 })
    await page.waitForTimeout(400)

    const rsvpSection = page.locator('.tk-section:has(.tk-rsvp)').first()
    await rsvpSection.scrollIntoViewIfNeeded()
    await page.waitForSelector('.tk-rsvp-closed-card')
    await page.waitForTimeout(600)

    const overflows = await rsvpSection.evaluate(el => el.scrollWidth > el.clientWidth)
    if (overflows) {
      throw new Error('Guard failed: RSVP closed section overflows horizontally (scrollWidth > clientWidth)')
    }

    const closedFile = 'rsvp-closed.png'
    const closedPath = path.join(outDirT014, closedFile)
    await rsvpSection.screenshot({ path: closedPath })
    await verifyAndSampleColors(page, closedPath, closedFile)
    await page.close()
  }

  // 4. The Wishes List
  {
    console.log('Capturing wishes-list.png...')
    const page = await context.newPage()
    await page.goto(`${BASE_URL}/__preview?preset=oltin-islimi&mode=public&nav=0`, { waitUntil: 'load' })
    await page.waitForSelector('.tk-root.tk-js')
    const btn = page.locator('.tk-cover-button, .tk-cover-btn').first()
    await btn.waitFor({ state: 'visible' })
    await btn.click()
    await page.locator('.tk-cover-overlay').waitFor({ state: 'detached', timeout: 5000 })
    await page.waitForTimeout(400)

    const wishesSection = page.locator('.tk-section:has(.tk-wishes)').first()
    await wishesSection.scrollIntoViewIfNeeded()
    await page.waitForSelector('.tk-wish-card')
    await page.waitForTimeout(600)

    const overflows = await wishesSection.evaluate(el => el.scrollWidth > el.clientWidth)
    if (overflows) {
      throw new Error('Guard failed: Wishes section overflows horizontally (scrollWidth > clientWidth)')
    }

    const wishesFile = 'wishes-list.png'
    const wishesPath = path.join(outDirT014, wishesFile)
    await wishesSection.screenshot({ path: wishesPath })
    await verifyAndSampleColors(page, wishesPath, wishesFile)
    await page.close()
  }

  await context.close()
  console.log('All 4 T-014 screenshots verified and saved to tasks/reports/img/T-014/!')
}

async function captureT013Screenshots(browser) {
  for (const preset of PRESETS) {
    console.log(`Processing mobile screenshots for ${preset}...`)
    const context = await browser.newContext({
      viewport: { width: 390, height: 844 },
      deviceScaleFactor: 2,
    })
    const page = await context.newPage()

    const targetUrl = `${BASE_URL}/__preview?preset=${preset}&mode=public&nav=0`
    await page.goto(targetUrl, { waitUntil: 'load' })
    await page.waitForSelector('.tk-root.tk-js')

    const btn = page.locator('.tk-cover-button, .tk-cover-btn').first()
    await btn.waitFor({ state: 'visible' })

    // Guard 1 & 2 before cover screenshot
    await assertCoverShot(page)

    // 1. Cover screenshot
    const coverFileName = `${preset}-cover.png`
    const coverPath = path.join(outDirT013, coverFileName)
    await page.screenshot({ path: coverPath })
    // Guard 4
    await verifyAndSampleColors(page, coverPath, coverFileName)

    // Click cover button
    await btn.click()

    // Wait 3s per spec
    await page.waitForTimeout(3000)

    // Guard 1 & 3 before full screenshot
    await assertFullShot(page)

    // 2. Full-page screenshot
    const fullFileName = `${preset}-full.png`
    const fullPath = path.join(outDirT013, fullFileName)
    await page.screenshot({ path: fullPath, fullPage: true })
    // Guard 4
    await verifyAndSampleColors(page, fullPath, fullFileName)

    await context.close()
  }

  // Desktop screenshot for oltin-islimi at 1280x800
  console.log('Processing desktop screenshot for oltin-islimi...')
  const desktopContext = await browser.newContext({
    viewport: { width: 1280, height: 800 },
    deviceScaleFactor: 2,
  })
  const desktopPage = await desktopContext.newPage()
  await desktopPage.goto(`${BASE_URL}/__preview?preset=oltin-islimi&mode=public&nav=0`, {
    waitUntil: 'load',
  })
  await desktopPage.waitForSelector('.tk-root.tk-js')

  const desktopBtn = desktopPage.locator('.tk-cover-button, .tk-cover-btn').first()
  await desktopBtn.waitFor({ state: 'visible' })
  await desktopBtn.click()

  await desktopPage.waitForTimeout(3000)

  // Guard 1 & 3 before full desktop screenshot
  await assertFullShot(desktopPage)

  const desktopFileName = 'oltin-islimi-desktop.png'
  const desktopPath = path.join(outDirT013, desktopFileName)
  await desktopPage.screenshot({ path: desktopPath, fullPage: true })
  // Guard 4
  await verifyAndSampleColors(desktopPage, desktopPath, desktopFileName)

  await desktopContext.close()
  console.log('All 9 T-013 screenshots verified and captured successfully!')
}

async function startMockApiServer(port = 5199) {
  const fullDocPath = path.join(codeDir, 'packages', 'kit', 'test', 'golden', 'v1-full.json')
  const fullDocJson = JSON.parse(fs.readFileSync(fullDocPath, 'utf8'))

  const server = http.createServer((req, res) => {
    const url = new URL(req.url || '/', `http://127.0.0.1:${port}`)
    const match = url.pathname.match(/^\/api\/public\/invitations\/([a-zA-Z0-9_-]+)/)
    if (match) {
      const slug = match[1]
      if (slug === 'not-found') {
        res.writeHead(404, { 'Content-Type': 'application/json' })
        res.end(JSON.stringify({ title: 'Not Found' }))
        return
      }

      const doc = JSON.parse(JSON.stringify(fullDocJson))
      if (PRESETS.includes(slug)) {
        doc.theme = { preset: slug }
      }
      else if (slug === 'cyrillic') {
        doc.defaultLocale = 'uz-Cyrl'
        doc.locales = ['uz-Cyrl', 'uz-Latn']
        doc.couple = {
          bride: { firstName: 'Лайло', lastName: 'Каримова' },
          groom: { firstName: 'Анвар', lastName: 'Раҳимов' },
        }
        if (doc.event?.parts?.[0]) {
          doc.event.parts[0].title = { 'uz-Cyrl': 'Наҳор оши' }
          doc.event.parts[0].venue = { name: 'Мумтоз тўйхонаси', address: 'Тошкент шаҳри' }
        }
      }

      res.writeHead(200, {
        'Content-Type': 'application/json',
        'ETag': `"version-${slug}-all"`,
      })
      res.end(JSON.stringify({
        slug,
        versionId: `version-${slug}`,
        doc,
      }))
      return
    }

    res.writeHead(404)
    res.end()
  })

  await new Promise((resolve, reject) => {
    server.listen(port, '127.0.0.1', () => resolve())
    server.on('error', reject)
  })
  console.log(`Mock API server listening on http://127.0.0.1:${port}`)
  return server
}

async function captureT030Screenshots(browser) {
  console.log('Processing T-030 public SSR screenshots...')
  const context = await browser.newContext({
    viewport: { width: 390, height: 844 },
    deviceScaleFactor: 2,
  })

  // 1. Public cover screenshot
  {
    console.log('Capturing public-cover.png...')
    const page = await context.newPage()
    await page.goto(`${BASE_URL}/gold`, { waitUntil: 'load' })
    await page.waitForSelector('.tk-root.tk-js')
    await page.waitForTimeout(1000)

    const btn = page.locator('.tk-cover-button, .tk-cover-btn').first()
    await btn.waitFor({ state: 'visible' })

    await assertCoverShot(page)

    const coverFile = 'public-cover.png'
    const coverPath = path.join(outDirT030, coverFile)
    await page.screenshot({ path: coverPath })
    await verifyAndSampleColors(page, coverPath, coverFile)

    // 2. Public opened full-page screenshot
    console.log('Capturing public-opened.png...')
    await btn.click()
    await page.locator('.tk-cover-overlay').waitFor({ state: 'detached', timeout: 5000 })
    await page.waitForTimeout(3000)

    await assertFullShot(page)

    const openedFile = 'public-opened.png'
    const openedPath = path.join(outDirT030, openedFile)
    await page.screenshot({ path: openedPath, fullPage: true })
    await verifyAndSampleColors(page, openedPath, openedFile)

    await page.close()
  }

  // 3. Public 404 page screenshot
  {
    console.log('Capturing public-404.png...')
    const page = await context.newPage()
    await page.goto(`${BASE_URL}/not-found`, { waitUntil: 'load' })
    await page.waitForSelector('.tk-error-page')
    await page.waitForTimeout(600)

    const notFoundFile = 'public-404.png'
    const notFoundPath = path.join(outDirT030, notFoundFile)
    await page.screenshot({ path: notFoundPath })
    await verifyAndSampleColors(page, notFoundPath, notFoundFile)
    await page.close()
  }

  await context.close()

  // 4. OG Image screenshot (1200x630)
  {
    console.log('Capturing og-image.png...')
    const ogContext = await browser.newContext({
      viewport: { width: 1200, height: 630 },
      deviceScaleFactor: 1,
    })
    const ogPage = await ogContext.newPage()
    await ogPage.goto(`${BASE_URL}/og/oltin-islimi.jpg`, { waitUntil: 'load' })

    const ogFile = 'og-image.png'
    const ogPath = path.join(outDirT030, ogFile)
    await ogPage.screenshot({ path: ogPath })
    await verifyAndSampleColors(ogPage, ogPath, ogFile)
    await ogContext.close()
  }

  console.log('All 4 T-030 screenshots verified and captured successfully!')
}

async function captureT030aScreenshots(browser) {
  console.log('\n--- Capturing T-030a Per-Invitation OG Screenshots ---')
  const outDirT030a = path.join(workspaceRoot, 'tasks', 'reports', 'img', 'T-030a')
  fs.mkdirSync(outDirT030a, { recursive: true })

  const items = [
    { slug: 'oltin-islimi', name: 'og-oltin-islimi' },
    { slug: 'rishton-zangori', name: 'og-rishton-zangori' },
    { slug: 'anor', name: 'og-anor' },
    { slug: 'zamonaviy', name: 'og-zamonaviy' },
    { slug: 'cyrillic', name: 'og-cyrillic' },
  ]

  const context = await browser.newContext({
    viewport: { width: 1200, height: 630 },
    deviceScaleFactor: 1,
  })

  for (const item of items) {
    console.log(`Capturing ${item.name}...`)
    const url = `${BASE_URL}/og/${item.slug}.jpg`
    const res = await fetch(url)
    if (!res.ok) {
      throw new Error(`Failed to fetch ${url}: ${res.status}`)
    }
    const buf = Buffer.from(await res.arrayBuffer())

    // Save binary JPEG directly
    const jpgPath = path.join(outDirT030a, `${item.name}.jpg`)
    fs.writeFileSync(jpgPath, buf)

    // Also view and screenshot in browser for PNG + color verification
    const page = await context.newPage()
    await page.goto(url, { waitUntil: 'load' })
    const pngPath = path.join(outDirT030a, `${item.name}.png`)
    await page.screenshot({ path: pngPath })
    await verifyAndSampleColors(page, pngPath, `${item.name}.png`)
    await page.close()
  }

  await context.close()
  console.log('All 5 T-030a OG screenshots captured and verified successfully!')
}

async function run() {
  const onlyT014 = process.argv.includes('--t014')
  const onlyT013 = process.argv.includes('--t013')
  const onlyT030 = process.argv.includes('--t030')
  const onlyT030a = process.argv.includes('--t030a')

  let serverProcess = null
  let mockApi = null
  const previewUrl = `${BASE_URL}/__preview`
  const targetCheckUrl = (onlyT030 || onlyT030a) ? `${BASE_URL}/` : previewUrl

  if (onlyT030 || onlyT030a || (!onlyT013 && !onlyT014)) {
    try {
      mockApi = await startMockApiServer(5199)
    }
    catch (err) {
      console.warn('Could not start mock API server (may already be running):', err.message)
    }
  }

  const serverAlreadyRunning = await isServerReady(targetCheckUrl)
  if (!serverAlreadyRunning) {
    console.log('Starting dev server on port 3000...')
    serverProcess = spawn('pnpm', ['--filter', '@taklifnoma/public', 'dev'], {
      cwd: codeDir,
      shell: true,
      stdio: 'pipe',
    })

    const ready = await waitForServer(targetCheckUrl)
    if (!ready) {
      stopServer(serverProcess)
      if (mockApi) mockApi.close()
      throw new Error('Dev server failed to start within timeout')
    }
    console.log('Dev server ready.')
  }
  else {
    console.log('Dev server already running on port 3000.')
  }

  let browser
  try {
    console.log('Launching Edge browser via playwright-core...')
    browser = await chromium.launch({
      channel: 'msedge',
      headless: true,
    })

    if (onlyT030a) {
      await captureT030aScreenshots(browser)
    }
    else if (onlyT030) {
      await captureT030Screenshots(browser)
    }
    else {
      if (!onlyT014) {
        await captureT013Screenshots(browser)
      }

      if (!onlyT013) {
        await captureT014Screenshots(browser)
      }

      await captureT030Screenshots(browser)
      await captureT030aScreenshots(browser)
    }
  }
  finally {
    if (browser) {
      await browser.close()
    }
    if (serverProcess) {
      console.log('Stopping dev server...')
      stopServer(serverProcess)
      console.log('Dev server stopped.')
    }
    if (mockApi) {
      console.log('Stopping mock API server...')
      await new Promise(r => mockApi.close(r))
      console.log('Mock API server stopped.')
    }
  }
}

run().catch((err) => {
  console.error('Screenshot script failed:', err)
  process.exit(1)
})
