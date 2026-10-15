import { describe, expect, it } from 'vitest'
import fullDocJson from '../../test/golden/v1-full.json' with { type: 'json' }
import type { InvitationDocument } from '../schema/index.js'
import { buildIcs, foldIcsLine, googleCalendarUrl } from './calendar.js'

const fullDoc = fullDocJson as unknown as InvitationDocument

describe('Calendar Links and ICS', () => {
  const fixedNow = 1761400000000 // Fixed epoch ms for deterministic tests

  describe('googleCalendarUrl', () => {
    it('generates valid Google Calendar URL for a part', () => {
      const part = fullDoc.event.parts[0]!
      const url = googleCalendarUrl(part, {
        doc: fullDoc,
        locale: 'uz-Latn',
        details: 'Iltimos, o\'z vaqtida tashrif buyuring',
      })

      expect(url).toContain('https://calendar.google.com/calendar/render?action=TEMPLATE')
      expect(url).toContain('text=' + encodeURIComponent('Nahor oshi — Anvar va Laylo nikoh to\'yi'))
      expect(url).toContain('ctz=Asia%2FTashkent')
      expect(url).toContain('location=' + encodeURIComponent('Mumtoz to\'yxonasi, Chilonzor tumani, Bunyodkor shoh ko\'chasi, 1-uy'))
      expect(url).toContain('dates=20261025T070000%2F20261025T090000')
      expect(url).toContain('details=' + encodeURIComponent('Iltimos, o\'z vaqtida tashrif buyuring'))
    })
  })

  describe('buildIcs', () => {
    it('generates valid RFC 5545 iCalendar string matching structure', () => {
      const ics = buildIcs({
        doc: fullDoc,
        locale: 'uz-Latn',
        parts: fullDoc.event.parts,
        uidBase: 'test-invitation-123',
        now: fixedNow,
        sequence: 1,
        url: 'https://taklifnoma.uz/i/example',
      })

      expect(ics).toContain('BEGIN:VCALENDAR\r\n')
      expect(ics).toContain('VERSION:2.0\r\n')
      expect(ics).toContain('PRODID:-//Taklifnoma//Invitation//EN\r\n')
      expect(ics).toContain('BEGIN:VTIMEZONE\r\nTZID:Asia/Tashkent\r\n')
      expect(ics).toContain('UID:test-invitation-123-nahor@taklifnoma\r\n')
      expect(ics).toContain('SEQUENCE:1\r\n')
      expect(ics).toContain('DTSTART;TZID=Asia/Tashkent:20261025T070000\r\n')
      expect(ics).toContain('DTEND;TZID=Asia/Tashkent:20261025T090000\r\n')
      expect(ics).toContain('URL:https://taklifnoma.uz/i/example\r\n')
      expect(ics).toContain('END:VCALENDAR\r\n')
    })

    it('matches golden document snapshot', () => {
      const ics = buildIcs({
        doc: fullDoc,
        locale: 'uz-Latn',
        parts: [fullDoc.event.parts[0]!],
        uidBase: 'snap-1',
        now: fixedNow,
      })

      expect(ics).toMatchSnapshot()
    })

    it('folds long lines at <= 75 octets and preserves text on unfolding', () => {
      const longCyrillicLine
        = 'SUMMARY:Ҳурматли меҳмонлар, сизни фарзандларимизнинг никоҳ тўйи муносабати билан ёзиладиган дастурхонга таклиф этамиз'
      const folded = foldIcsLine(longCyrillicLine)
      const lines = folded.split('\r\n')

      expect(lines.length).toBeGreaterThan(1)
      const encoder = new TextEncoder()
      for (const line of lines) {
        expect(encoder.encode(line).length).toBeLessThanOrEqual(75)
      }

      // Unfold per RFC 5545: CRLF + space is replaced with empty string
      const unfolded = folded.replace(/\r\n /g, '')
      expect(unfolded).toBe(longCyrillicLine)
    })

    it('escapes special characters correctly (\\, ;, ,, newline)', () => {
      const partWithSpecials = {
        ...fullDoc.event.parts[0]!,
        label: {
          'uz-Latn': 'Part; with, special \\ chars\nand newline',
        },
      }

      const ics = buildIcs({
        doc: fullDoc,
        locale: 'uz-Latn',
        parts: [partWithSpecials],
        uidBase: 'esc-1',
        now: fixedNow,
      })

      expect(ics).toContain('Part\\; with\\, special \\\\ chars\\nand newline')
    })
  })
})
