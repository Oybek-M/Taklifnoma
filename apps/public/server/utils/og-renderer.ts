import * as fs from 'node:fs'
import * as path from 'node:path'
import { createCanvas, GlobalFonts, Image } from '@napi-rs/canvas'
import type { InvitationDocument, Locale } from '@taklifnoma/kit/og'
import {
  FONT_REGISTRY,
  FONT_SUBSETS,
  formatDate,
  getFont,
  ORNAMENTS,
  PRESETS,
  resolveText,
} from '@taklifnoma/kit/og'

let fontsRegistered = false

function findFontsDir(): string | null {
  const candidates: string[] = [
    path.resolve(process.cwd(), 'public/fonts'),
    path.resolve(process.cwd(), '.output/public/fonts'),
    path.resolve(process.cwd(), 'apps/public/public/fonts'),
  ]
  const metaDir = typeof import.meta.dirname === 'string'
    ? import.meta.dirname
    : (typeof __dirname === 'string' ? __dirname : '')
  if (metaDir) {
    candidates.push(
      path.resolve(metaDir, '../../public/fonts'),
      path.resolve(metaDir, '../../../public/fonts'),
      path.resolve(metaDir, '../../../../public/fonts'),
    )
  }
  for (const c of candidates) {
    if (fs.existsSync(c)) {
      return c
    }
  }
  return null
}

export function registerFonts(): void {
  if (fontsRegistered) return

  const fontsDir = findFontsDir()
  if (!fontsDir) {
    fontsRegistered = true
    return
  }

  for (const font of FONT_REGISTRY) {
    const fontDir = path.join(fontsDir, font.id)
    if (!fs.existsSync(fontDir)) continue

    for (const weight of font.weights) {
      for (const subset of FONT_SUBSETS) {
        const file = path.join(fontDir, `${weight}-${subset}.woff2`)
        if (fs.existsSync(file)) {
          try {
            GlobalFonts.registerFromPath(file, font.family)
          }
          catch {
            // Ignore individual subset registration errors
          }
        }
      }
    }
  }

  fontsRegistered = true
}

// In-memory LRU cache for 50 entries (Spec §1.6)
const MAX_CACHE_SIZE = 50
const ogCache = new Map<string, Buffer>()

export function getCachedOgImage(key: string): Buffer | undefined {
  const buf = ogCache.get(key)
  if (buf) {
    ogCache.delete(key)
    ogCache.set(key, buf)
  }
  return buf
}

export function setCachedOgImage(key: string, buf: Buffer): void {
  if (ogCache.size >= MAX_CACHE_SIZE) {
    const oldestKey = ogCache.keys().next().value
    if (oldestKey !== undefined) {
      ogCache.delete(oldestKey)
    }
  }
  ogCache.set(key, buf)
}

export function clearOgCache(): void {
  ogCache.clear()
}

function drawDivider(ctx: ReturnType<typeof createCanvas>['getContext'] extends (type: '2d') => infer C ? C : never, cx: number, cy: number, color: string): void {
  ctx.save()
  ctx.strokeStyle = color
  ctx.lineWidth = 2
  ctx.beginPath()
  ctx.moveTo(cx - 140, cy)
  ctx.lineTo(cx - 20, cy)
  ctx.moveTo(cx + 20, cy)
  ctx.lineTo(cx + 140, cy)
  ctx.stroke()

  ctx.fillStyle = color
  ctx.beginPath()
  ctx.arc(cx, cy, 5, 0, Math.PI * 2)
  ctx.fill()
  ctx.restore()
}

export interface RenderOgOptions {
  generic?: boolean
}

export async function renderOgImage(
  snapshot?: { doc?: InvitationDocument } | null,
  options?: RenderOgOptions,
): Promise<Buffer> {
  registerFonts()

  const doc = snapshot?.doc
  const isGeneric = options?.generic || !doc

  const presetId = doc?.theme?.preset || 'oltin-islimi'
  const preset = PRESETS.find(p => p.id === presetId) || PRESETS[0]!

  const colors = {
    bg: doc?.theme?.colors?.bg || preset.theme.colors.bg,
    surface: doc?.theme?.colors?.surface || preset.theme.colors.surface,
    text: doc?.theme?.colors?.text || preset.theme.colors.text,
    muted: doc?.theme?.colors?.muted || preset.theme.colors.muted,
    primary: doc?.theme?.colors?.primary || preset.theme.colors.primary,
  }

  const displayFontId = doc?.theme?.fonts?.display || preset.theme.fonts.display
  const displayFont = getFont(displayFontId)?.family || 'serif'

  const bodyFontId = doc?.theme?.fonts?.body || preset.theme.fonts.body
  const bodyFont = getFont(bodyFontId)?.family || 'sans-serif'

  const canvas = createCanvas(1200, 630)
  const ctx = canvas.getContext('2d')

  // Background
  ctx.fillStyle = colors.bg
  ctx.fillRect(0, 0, 1200, 630)

  // Outer primary border
  ctx.strokeStyle = colors.primary
  ctx.lineWidth = 16
  ctx.strokeRect(8, 8, 1184, 614)

  // Inner subtle frame
  ctx.strokeStyle = colors.muted
  ctx.globalAlpha = 0.25
  ctx.lineWidth = 2
  ctx.strokeRect(28, 28, 1144, 574)
  ctx.globalAlpha = 1.0

  // Corner accents
  ctx.fillStyle = colors.primary
  const cSize = 14
  ctx.fillRect(28, 28, cSize, 3)
  ctx.fillRect(28, 28, 3, cSize)
  ctx.fillRect(1172 - cSize, 28, cSize, 3)
  ctx.fillRect(1169, 28, 3, cSize)
  ctx.fillRect(28, 599, cSize, 3)
  ctx.fillRect(28, 602 - cSize, 3, cSize)
  ctx.fillRect(1172 - cSize, 599, cSize, 3)
  ctx.fillRect(1169, 602 - cSize, 3, cSize)

  ctx.textAlign = 'center'
  ctx.textBaseline = 'middle'

  if (isGeneric) {
    // Brand title
    ctx.font = `bold 76px "${displayFont}", serif`
    ctx.fillStyle = colors.text
    ctx.fillText('Taklifnoma', 600, 260)

    // Divider
    drawDivider(ctx, 600, 335, colors.primary)

    // Subtitle
    ctx.font = `500 28px "${bodyFont}", sans-serif`
    ctx.fillStyle = colors.muted
    ctx.fillText('Elektron taklifnomalar', 600, 400)

    return canvas.toBuffer('image/jpeg', 82)
  }

  // --- Dynamic invitation content ---
  const locale: Locale = (doc.defaultLocale as Locale) || 'uz-Latn'

  // 1. Event badge from hero or doc title (never guest/group name)
  let eventTypeLabel = ''
  const heroSection = doc.sections.find(s => s.type === 'hero')
  if (heroSection?.props && typeof heroSection.props === 'object' && 'badge' in heroSection.props) {
    eventTypeLabel = resolveText((heroSection.props as { badge?: Parameters<typeof resolveText>[0] }).badge, { doc, locale })
  }
  if (!eventTypeLabel && doc.event.title) {
    eventTypeLabel = resolveText(doc.event.title, { doc, locale })
  }
  if (!eventTypeLabel) {
    eventTypeLabel = 'TAKLIFNOMA'
  }
  eventTypeLabel = eventTypeLabel.toUpperCase()

  ctx.font = `600 24px "${bodyFont}", sans-serif`
  ctx.fillStyle = colors.primary
  ctx.fillText(eventTypeLabel, 600, 160)

  // 2. Names (Couple, celebrant, or Host)
  let names: string
  const groom = doc.event.people.find(p => p.role === 'groom')
  const bride = doc.event.people.find(p => p.role === 'bride')
  const firstPerson = doc.event.people[0]
  const firstHost = doc.event.hosts?.[0]
  if (groom && bride) {
    const p1 = resolveText(groom.name, { doc, locale })
    const p2 = resolveText(bride.name, { doc, locale })
    names = p1 && p2 ? `${p1} va ${p2}` : (p1 || p2)
  }
  else if (firstPerson) {
    names = resolveText(firstPerson.name, { doc, locale })
  }
  else if (firstHost) {
    names = resolveText(firstHost.label, { doc, locale })
  }
  else {
    names = resolveText(doc.event.title, { doc, locale })
  }

  // Auto font-size clamp for long names
  let fontSize = 68
  ctx.font = `bold ${fontSize}px "${displayFont}", serif`
  let measured = ctx.measureText(names).width
  while (measured > 1000 && fontSize > 36) {
    fontSize -= 4
    ctx.font = `bold ${fontSize}px "${displayFont}", serif`
    measured = ctx.measureText(names).width
  }
  ctx.fillStyle = colors.text
  ctx.fillText(names, 600, 250)

  // 3. Ornament SVG or divider
  const ornamentKey = preset.theme.ornament
  const ornamentSvg = ornamentKey && ORNAMENTS[ornamentKey] ? ORNAMENTS[ornamentKey].svg : ''
  let drawnSvg = false
  if (ornamentSvg) {
    try {
      const coloredSvg = ornamentSvg.replace(/currentColor/g, colors.primary)
      const img = new Image()
      img.src = Buffer.from(coloredSvg)
      ctx.drawImage(img, 440, 318, 320, 36)
      drawnSvg = true
    }
    catch {
      drawnSvg = false
    }
  }
  if (!drawnSvg) {
    drawDivider(ctx, 600, 335, colors.primary)
  }

  // 4. Date of first visible part
  const firstPart = doc.event.parts?.[0]
  let dateText = ''
  if (firstPart?.start) {
    dateText = formatDate(firstPart.start, locale)
  }
  if (dateText) {
    ctx.font = `600 32px "${bodyFont}", sans-serif`
    ctx.fillStyle = colors.text
    ctx.fillText(dateText, 600, 410)
  }

  // 5. Venue name of first visible part
  let venueText = ''
  if (firstPart?.venue?.name) {
    venueText = resolveText(firstPart.venue.name, { doc, locale })
    if (firstPart.venue.address) {
      const address = resolveText(firstPart.venue.address, { doc, locale })
      if (address && !venueText.includes(address)) {
        venueText = `${venueText}, ${address}`
      }
    }
  }
  if (venueText) {
    ctx.font = `500 24px "${bodyFont}", sans-serif`
    ctx.fillStyle = colors.muted
    ctx.fillText(venueText, 600, 465)
  }

  return canvas.toBuffer('image/jpeg', 82)
}
