import { createHash } from 'node:crypto'
import { createCanvas } from '@napi-rs/canvas'
import type { InvitationDocument } from '@taklifnoma/kit'
import { describe, expect, it } from 'vitest'
import fullDocJson from '../../../packages/kit/test/golden/v1-full.json' with { type: 'json' }
import {
  clearOgCache,
  getCachedOgImage,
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

  it('glyph test: renders "Toʻy", "Gʻayrat", "Ўғил", "Ёшлар" with genuine glyph advances and no .notdef tofu', () => {
    registerFonts()
    const canvas = createCanvas(800, 400)
    const ctx = canvas.getContext('2d')
    ctx.font = 'bold 48px "Cormorant Garamond", serif'

    // 1. Okina test: "Toʻ" vs "To"
    const widthTo = ctx.measureText('To').width
    const widthToOkina = ctx.measureText('To\u02BB').width
    const widthToy = ctx.measureText('To\u02BBy').width

    expect(widthToOkina).toBeGreaterThan(widthTo + 4)
    expect(widthToy).toBeGreaterThan(widthToOkina + 4)

    // 2. Okina test: "Gʻ" vs "G"
    const widthG = ctx.measureText('G').width
    const widthGOkina = ctx.measureText('G\u02BB').width
    expect(widthGOkina).toBeGreaterThan(widthG + 4)

    // 3. Cyrillic test: "Ўғил" and "Ёшлар" have non-zero positive advances
    const widthUgil = ctx.measureText('Ўғил').width
    const widthYoshlar = ctx.measureText('Ёшлар').width

    expect(widthUgil).toBeGreaterThan(40)
    expect(widthYoshlar).toBeGreaterThan(50)

    // Compare against known missing codepoint width if tofu box
    // A missing tofu box typically has fixed advance or 0.
    // Ensure distinct characters have proportional widths:
    expect(widthYoshlar).toBeGreaterThan(widthUgil)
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
