import { spawn, execSync } from 'node:child_process'
import * as fs from 'node:fs'
import * as path from 'node:path'
import { chromium } from 'playwright-core'

const PRESETS = ['oltin-islimi', 'rishton-zangori', 'anor', 'zamonaviy']
const PORT = 3000
const BASE_URL = `http://localhost:${PORT}`

const scriptsDir = import.meta.dirname
const codeDir = path.resolve(scriptsDir, '..')
const workspaceRoot = path.resolve(codeDir, '..')
const outDir = path.join(workspaceRoot, 'tasks', 'reports', 'img', 'T-013')

fs.mkdirSync(outDir, { recursive: true })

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

async function run() {
  let serverProcess = null
  const previewUrl = `${BASE_URL}/__preview`

  const serverAlreadyRunning = await isServerReady(previewUrl)
  if (!serverAlreadyRunning) {
    console.log('Starting dev server on port 3000...')
    serverProcess = spawn('pnpm', ['--filter', '@taklifnoma/public', 'dev'], {
      cwd: codeDir,
      shell: true,
      stdio: 'pipe',
    })

    const ready = await waitForServer(previewUrl)
    if (!ready) {
      stopServer(serverProcess)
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

    for (const preset of PRESETS) {
      console.log(`Capturing mobile screenshots for ${preset}...`)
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

      // 1. Cover screenshot before click
      const coverPath = path.join(outDir, `${preset}-cover.png`)
      await page.screenshot({ path: coverPath })
      console.log(`Saved: ${coverPath}`)

      // Click cover button
      await btn.click()

      // Wait 3s per spec
      await page.waitForTimeout(3000)

      // Scroll down and up to trigger IntersectionObservers on all sections
      await page.evaluate(async () => {
        window.scrollTo(0, document.body.scrollHeight)
        await new Promise(r => setTimeout(r, 400))
        window.scrollTo(0, 0)
      })
      await page.waitForTimeout(400)

      // 2. Full-page screenshot after click
      const fullPath = path.join(outDir, `${preset}-full.png`)
      await page.screenshot({ path: fullPath, fullPage: true })
      console.log(`Saved: ${fullPath}`)

      await context.close()
    }

    // Desktop screenshot for oltin-islimi at 1280x800
    console.log('Capturing desktop screenshot for oltin-islimi...')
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

    // Scroll down and up
    await desktopPage.evaluate(async () => {
      window.scrollTo(0, document.body.scrollHeight)
      await new Promise(r => setTimeout(r, 400))
      window.scrollTo(0, 0)
    })
    await desktopPage.waitForTimeout(400)

    const desktopPath = path.join(outDir, 'oltin-islimi-desktop.png')
    await desktopPage.screenshot({ path: desktopPath, fullPage: true })
    console.log(`Saved: ${desktopPath}`)

    await desktopContext.close()
    console.log('All screenshots captured successfully!')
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
  }
}

run().catch((err) => {
  console.error('Screenshot script failed:', err)
  process.exit(1)
})
