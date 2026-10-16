import { describe, expect, it } from 'vitest'
import fullDocJson from '../../test/golden/v1-full.json' with { type: 'json' }
import type { InvitationDocument } from '../schema/index.js'
import {
  buildPartIcs,
  escapeIcsText,
  foldIcsLine,
  formatTashkentCompact,
  formatUtcCompact,
} from './ics.js'

const fullDoc = fullDocJson as unknown as InvitationDocument

describe('Pure ICS builder (packages/kit/src/calendar/ics.ts)', () => {
  const fixedNow = 1761400000000 // 2025-10-25T13:46:40.000Z

  it('escapes special characters correctly (\\, ;, ,, newline)', () => {
    expect(escapeIcsText('Hello, world; test \\ backslash\nnext line\r\nthird line')).toBe(
      'Hello\\, world\\; test \\\\ backslash\\nnext line\\nthird line',
    )
  })

  it('folds lines at <= 75 octets with Cyrillic and Uzbek apostrophe without splitting characters', () => {
    const textWithUzbekAndCyrillic
      = 'DESCRIPTION:Toʻylar muborak boʻlsin! Ҳурматли меҳмонлар, сизни фарзандларимизнинг никоҳ тўйига таклиф этамиз.'

    const folded = foldIcsLine(textWithUzbekAndCyrillic)
    const lines = folded.split('\r\n')

    expect(lines.length).toBeGreaterThan(1)

    const encoder = new TextEncoder()
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i]!
      const bytes = encoder.encode(line).length
      expect(bytes).toBeLessThanOrEqual(75)
      if (i > 0) {
        expect(line.startsWith(' ')).toBe(true)
      }
    }

    // Unfolding (CRLF + space -> "") yields the exact original line
    const unfolded = folded.replace(/\r\n /g, '')
    expect(unfolded).toBe(textWithUzbekAndCyrillic)
  })

  it('ends every line with CRLF and contains standard VTIMEZONE block for Asia/Tashkent', () => {
    const part = fullDoc.event.parts[0]!
    const ics = buildPartIcs({
      uid: 'v1-part-1@taklif.2007.uz',
      part,
      doc: fullDoc,
      locale: 'uz-Latn',
      now: fixedNow,
      pageUrl: 'https://taklif.2007.uz/example',
    })

    // Must end with CRLF
    expect(ics.endsWith('\r\n')).toBe(true)

    // Check each line delimiter
    const lines = ics.slice(0, -2).split('\r\n')
    expect(lines.length).toBeGreaterThan(10)
    for (const line of lines) {
      expect(line).not.toContain('\r')
      expect(line).not.toContain('\n')
    }

    // Check VCALENDAR header
    expect(ics).toContain('BEGIN:VCALENDAR\r\n')
    expect(ics).toContain('VERSION:2.0\r\n')
    expect(ics).toContain('PRODID:-//Taklifnoma//EN\r\n')
    expect(ics).toContain('CALSCALE:GREGORIAN\r\n')
    expect(ics).toContain('METHOD:PUBLISH\r\n')

    // Check VTIMEZONE
    expect(ics).toContain(
      [
        'BEGIN:VTIMEZONE',
        'TZID:Asia/Tashkent',
        'BEGIN:STANDARD',
        'DTSTART:19700101T000000',
        'TZOFFSETFROM:+0500',
        'TZOFFSETTO:+0500',
        'TZNAME:+05',
        'END:STANDARD',
        'END:VTIMEZONE',
      ].join('\r\n'),
    )
  })

  it('builds VEVENT with UID, DTSTAMP, DTSTART, DTEND, SUMMARY, LOCATION, DESCRIPTION, GEO, and URL', () => {
    const part = fullDoc.event.parts[0]!
    const ics = buildPartIcs({
      uid: 'my-version-p1@taklif.2007.uz',
      part,
      doc: fullDoc,
      locale: 'uz-Latn',
      now: fixedNow,
      pageUrl: 'https://taklif.2007.uz/anvar-laylo',
    })

    expect(ics).toContain('BEGIN:VEVENT\r\n')
    expect(ics).toContain('UID:my-version-p1@taklif.2007.uz\r\n')
    expect(ics).toContain('DTSTAMP:20251025T134640Z\r\n')
    expect(ics).toContain('DTSTART;TZID=Asia/Tashkent:20261025T070000\r\n')
    expect(ics).toContain('DTEND;TZID=Asia/Tashkent:20261025T090000\r\n')
    expect(ics).toContain('SUMMARY:Nahor oshi — Anvar va Laylo nikoh to\'yi\r\n')
    expect(ics).toContain('LOCATION:Mumtoz to\'yxonasi\\, Chilonzor tumani\\, Bunyodkor shoh ko\'chasi\\, 1\r\n -uy\r\n')
    expect(ics).toContain('DESCRIPTION:https://taklif.2007.uz/anvar-laylo\r\n')
    expect(ics).toContain('GEO:41.2858;69.2036\r\n')
    expect(ics).toContain('URL:https://taklif.2007.uz/anvar-laylo\r\n')
    expect(ics).toContain('END:VEVENT\r\n')
    expect(ics).toContain('END:VCALENDAR\r\n')
  })

  it('includes landmark in DESCRIPTION when present', () => {
    const partWithLandmark = {
      ...fullDoc.event.parts[0]!,
      venue: {
        ...fullDoc.event.parts[0]!.venue,
        landmark: {
          'uz-Latn': 'Mo\'ljal: Janubiy vokzal',
        },
      },
    }
    const ics = buildPartIcs({
      uid: 'landmark-test@taklif.2007.uz',
      part: partWithLandmark,
      doc: fullDoc,
      locale: 'uz-Latn',
      pageUrl: 'https://taklif.2007.uz/anvar-laylo',
    })

    expect(ics).toContain('DESCRIPTION:Mo\'ljal: Janubiy vokzal\\nhttps://taklif.2007.uz/anvar-laylo\r\n')
  })

  it('defaults DTEND to start + 2 hours when part.end is undefined', () => {
    const partWithoutEnd = {
      ...fullDoc.event.parts[0]!,
      end: undefined,
    }
    const ics = buildPartIcs({
      uid: 'part-no-end@taklif.2007.uz',
      part: partWithoutEnd,
      doc: fullDoc,
      now: fixedNow,
    })

    // Start is 07:00, so end must be 09:00 (+2h)
    expect(ics).toContain('DTSTART;TZID=Asia/Tashkent:20261025T070000\r\n')
    expect(ics).toContain('DTEND;TZID=Asia/Tashkent:20261025T090000\r\n')
  })

  it('formats Tashkent and UTC compact timestamps properly', () => {
    expect(formatTashkentCompact('2026-10-25T07:00:00+05:00')).toBe('20261025T070000')
    expect(formatUtcCompact(1761400000000)).toBe('20251025T134640Z')
  })
})
