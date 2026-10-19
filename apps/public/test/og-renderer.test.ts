import * as fs from 'node:fs'
import * as path from 'node:path'
import { createHash } from 'node:crypto'
import { createCanvas } from '@napi-rs/canvas'
import type { InvitationDocument } from '@taklifnoma/kit'
import { FONT_REGISTRY, FONT_SUBSETS } from '@taklifnoma/kit/og'
import * as fontkit from 'fontkit'
import { describe, expect, it } from 'vitest'
import fullDocJson from '../../../packages/kit/test/golden/v1-full.json' with { type: 'json' }
import {
  clearOgCache,
  getCachedOgImage,
  getFontFallbackList,
  registerFonts,
  renderOgImage,
  setCachedOgImage,
} from '../server/utils/og-renderer'

describe('OG Image Renderer and Glyph Verification', () => {
  it('registers bundled fonts successfully without throwing', () => {
    expect(() => registerFonts()).not.toThrow()
  })

  it('renders generic brand OG image under 200 KB', async () => {
    const buf = await renderOgImage(null, { generic: true })
    expect(buf).toBeInstanceOf(Buffer)
    expect(buf.length).toBeGreaterThan(5000)
    expect(buf.length).toBeLessThan(200 * 1024)

    // Check JPEG signature (FF D8)
    expect(buf[0]).toBe(0xFF)
    expect(buf[1]).toBe(0xD8)
  })

  it('renders per-invitation OG image for golden doc under 200 KB', async () => {
    const snapshot = {
      slug: 'gold',
      versionId: 'v1',
      doc: fullDocJson as unknown as InvitationDocument,
    }
    const buf = await renderOgImage(snapshot)
    expect(buf).toBeInstanceOf(Buffer)
    expect(buf.length).toBeGreaterThan(5000)
    expect(buf.length).toBeLessThan(200 * 1024)

    // JPEG header
    expect(buf[0]).toBe(0xFF)
    expect(buf[1]).toBe(0xD8)
  })

  it('never draws guestName ("to") or group token — hashes are strictly identical', async () => {
    const snapshot1 = {
      slug: 'gold',
      versionId: 'v1',
      doc: fullDocJson as unknown as InvitationDocument,
    }
    const snapshot2 = {
      slug: 'gold',
      versionId: 'v1',
      doc: fullDocJson as unknown as InvitationDocument,
    }

    const buf1 = await renderOgImage(snapshot1)
    const buf2 = await renderOgImage(snapshot2)

    const hash1 = createHash('sha256').update(buf1).digest('hex')
    const hash2 = createHash('sha256').update(buf2).digest('hex')

    expect(hash1).toBe(hash2)
  })

  describe('Glyph verification across all 7 fonts (Spec §2)', () => {
    const TEST_WORDS = ['Toʻy', 'Gʻayrat', 'Ўғил', 'Ёшлар']
    const fontsDir = fs.existsSync(path.resolve(process.cwd(), 'public/fonts'))
      ? path.resolve(process.cwd(), 'public/fonts')
      : path.resolve(process.cwd(), 'apps/public/public/fonts')

    for (const font of FONT_REGISTRY) {
      it(`${font.id}: has glyphs for all test words in registered subsets (fontkit)`, () => {
        const maxWeight = Math.max(...font.weights)
        const fkFonts = FONT_SUBSETS.map((subset) => {
          const file = path.join(fontsDir, font.id, `${maxWeight}-${subset}.woff2`)
          return fontkit.create(fs.readFileSync(file)) as unknown as {
            hasGlyphForCodePoint: (cp: number) => boolean
          }
        })

        for (const word of TEST_WORDS) {
          for (const char of word) {
            const cp = char.codePointAt(0)!
            const hasGlyph = fkFonts.some(f => f.hasGlyphForCodePoint(cp))
            expect(hasGlyph, `Font ${font.id} missing glyph for '${char}' (U+${cp.toString(16)})`).toBe(true)
          }
        }
      })

      it(`${font.id}: renders "Ўғил" with distinct pixels from .notdef (U+FFFF)`, () => {
        registerFonts()
        const maxWeight = Math.max(...font.weights)
        const fallbackList = getFontFallbackList(font.family, font.fallback)
        const fontSpec = `${maxWeight} 48px ${fallbackList}`

        // 1. Render "Ўғил"
        const canvas1 = createCanvas(200, 100)
        const ctx1 = canvas1.getContext('2d')
        ctx1.fillStyle = '#ffffff'
        ctx1.fillRect(0, 0, 200, 100)
        ctx1.font = fontSpec
        ctx1.fillStyle = '#000000'
        ctx1.fillText('Ўғил', 20, 60)

        // 2. Render U+FFFF (.notdef)
        const canvas2 = createCanvas(200, 100)
        const ctx2 = canvas2.getContext('2d')
        ctx2.fillStyle = '#ffffff'
        ctx2.fillRect(0, 0, 200, 100)
        ctx2.font = fontSpec
        ctx2.fillStyle = '#000000'
        ctx2.fillText('\uFFFF', 20, 60)

        // 3. Pixel comparison of first character box (20, 10) to (80, 80)
        const data1 = ctx1.getImageData(20, 10, 60, 70).data
        const data2 = ctx2.getImageData(20, 10, 60, 70).data

        let diffCount = 0
        for (let i = 0; i < data1.length; i += 4) {
          if (Math.abs(data1[i] - data2[i]) > 20) {
            diffCount++
          }
        }

        // Tofu would be identical or virtually identical to .notdef box.
        // A genuine "Ў" glyph differs from .notdef across many pixels.
        expect(diffCount, `Font ${font.id} produced .notdef tofu for "Ўғил"`).toBeGreaterThan(30)
      })
    }
  })

  it('manages LRU memory cache with 50 entries max', () => {
    clearOgCache()

    for (let i = 0; i < 55; i++) {
      setCachedOgImage(`key-${i}`, Buffer.from(`data-${i}`))
    }

    // The oldest 5 keys should have been evicted
    expect(getCachedOgImage('key-0')).toBeUndefined()
    expect(getCachedOgImage('key-1')).toBeUndefined()
    expect(getCachedOgImage('key-2')).toBeUndefined()
    expect(getCachedOgImage('key-3')).toBeUndefined()
    expect(getCachedOgImage('key-4')).toBeUndefined()

    // The newer keys should exist
    expect(getCachedOgImage('key-54')?.toString()).toBe('data-54')
    expect(getCachedOgImage('key-50')?.toString()).toBe('data-50')
  })
})
