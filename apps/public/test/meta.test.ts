import type { InvitationDocument } from '@taklifnoma/kit'
import { describe, expect, it } from 'vitest'
import fullDocJson from '../../packages/kit/test/golden/v1-full.json' with { type: 'json' }
import {
  buildCanonicalUrl,
  buildMetaDescription,
  buildMetaTitle,
  sanitizeGuestName,
  selectLocale,
} from '../app/utils/meta.js'

const fullDoc = fullDocJson as unknown as InvitationDocument

describe('Public SSR Meta & Utility functions (app/utils/meta.ts)', () => {
  describe('sanitizeGuestName', () => {
    it('trims leading and trailing whitespace', () => {
      expect(sanitizeGuestName('   Jasur va Dilnoza   ')).toBe('Jasur va Dilnoza')
    })

    it('clamps strings longer than 40 characters to 40 characters', () => {
      const longName = 'Hurmatli do\'stlarimiz va qarindoshlarimiz jamoasi'
      const sanitized = sanitizeGuestName(longName)
      expect(sanitized.length).toBe(40)
      expect(sanitized).toBe(longName.slice(0, 40))
    })

    it('strips HTML/script tags and control characters', () => {
      expect(sanitizeGuestName('<script>alert(1)</script>Jasur')).toBe('alert(1)Jasur')
      expect(sanitizeGuestName('Ali\u0000\u001FVali')).toBe('AliVali')
    })

    it('returns empty string for non-string input', () => {
      expect(sanitizeGuestName(undefined)).toBe('')
      expect(sanitizeGuestName(null)).toBe('')
      expect(sanitizeGuestName(12345)).toBe('')
      expect(sanitizeGuestName({})).toBe('')
    })
  })

  describe('selectLocale', () => {
    it('selects valid locale when included in doc.locales', () => {
      expect(selectLocale('uz-Cyrl', ['uz-Latn', 'uz-Cyrl', 'ru'], 'uz-Latn')).toBe('uz-Cyrl')
      expect(selectLocale('ru', ['uz-Latn', 'uz-Cyrl', 'ru'], 'uz-Latn')).toBe('ru')
    })

    it('falls back to defaultLocale when requested locale is not in doc.locales', () => {
      expect(selectLocale('en', ['uz-Latn', 'uz-Cyrl', 'ru'], 'uz-Latn')).toBe('uz-Latn')
      expect(selectLocale('de', ['uz-Latn', 'uz-Cyrl'], 'uz-Latn')).toBe('uz-Latn')
      expect(selectLocale(undefined, ['uz-Latn', 'uz-Cyrl'], 'uz-Latn')).toBe('uz-Latn')
    })
  })

  describe('buildCanonicalUrl', () => {
    it('strips query parameters and trailing slash', () => {
      const url = buildCanonicalUrl('https://taklif.2007.uz/', 'anvar-laylo')
      expect(url).toBe('https://taklif.2007.uz/anvar-laylo')
      expect(url).not.toContain('?to=')
      expect(url).not.toContain('&g=')
    })

    it('escapes slug properly', () => {
      const url = buildCanonicalUrl('https://taklif.2007.uz', 'to\'y-2026')
      expect(url).toBe('https://taklif.2007.uz/to\'y-2026')
    })
  })

  describe('buildMetaTitle', () => {
    it('produces <names> — <event title> format', () => {
      const title = buildMetaTitle(fullDoc, 'uz-Latn')
      expect(title).toBe('Anvar va Laylo — Anvar va Laylo nikoh to\'yi')
    })

    it('uses localized connector word for Russian and English', () => {
      const titleRu = buildMetaTitle(fullDoc, 'ru')
      expect(titleRu).toBe('Анвар и Лайло — Свадьба Анвара и Лайло')
    })
  })

  describe('buildMetaDescription', () => {
    it('produces formatted date + venue city/address', () => {
      const desc = buildMetaDescription(fullDoc, 'uz-Latn')
      expect(desc).toContain('25-oktabr, 2026-yil, yakshanba')
      expect(desc).toContain('Chilonzor tumani, Bunyodkor shoh ko\'chasi, 1-uy')
    })
  })
})
