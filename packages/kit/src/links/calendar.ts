import { formatCoord } from './maps.js'
import { toTashkentParts } from '../datetime/tashkent.js'
import type { InvitationDocument, Locale, Part } from '../schema/index.js'
import { resolveText } from '../bindings/resolve.js'
import { pickText } from '../text/localize.js'

export const DEFAULT_PART_DURATION_MIN = 180

export interface CalendarContext {
  doc: InvitationDocument
  locale: Locale
  details?: string
}

export interface BuildIcsInput {
  doc: InvitationDocument
  locale: Locale
  parts: Part[]
  uidBase: string
  now: number
  sequence?: number
  url?: string
}

function formatTashkentCompact(iso: string): string {
  const p = toTashkentParts(iso)
  const Y = String(p.year).padStart(4, '0')
  const M = String(p.month).padStart(2, '0')
  const D = String(p.day).padStart(2, '0')
  const h = String(p.hour).padStart(2, '0')
  const m = String(p.minute).padStart(2, '0')
  return `${Y}${M}${D}T${h}${m}00`
}

function formatUtcCompact(epochMs: number): string {
  const d = new Date(epochMs)
  const Y = d.getUTCFullYear()
  const M = String(d.getUTCMonth() + 1).padStart(2, '0')
  const D = String(d.getUTCDate()).padStart(2, '0')
  const h = String(d.getUTCHours()).padStart(2, '0')
  const m = String(d.getUTCMinutes()).padStart(2, '0')
  const s = String(d.getUTCSeconds()).padStart(2, '0')
  return `${Y}${M}${D}T${h}${m}${s}Z`
}

function escapeIcsText(s: string): string {
  return s
    .replace(/\\/g, '\\\\')
    .replace(/;/g, '\\;')
    .replace(/,/g, '\\,')
    .replace(/\r?\n/g, '\\n')
}

export function foldIcsLine(line: string): string {
  const encoder = new TextEncoder()
  const lineBytes = encoder.encode(line)
  if (lineBytes.length <= 75) {
    return line
  }

  const chunks: string[] = []
  let currentChunk = ''
  let currentBytes = 0
  let isFirst = true

  for (const char of line) {
    const charBytes = encoder.encode(char).length
    const maxBytes = isFirst ? 75 : 74 // continuation line has 1 space prefix

    if (currentBytes + charBytes > maxBytes) {
      chunks.push(currentChunk)
      currentChunk = char
      currentBytes = charBytes
      isFirst = false
    }
    else {
      currentChunk += char
      currentBytes += charBytes
    }
  }

  if (currentChunk.length > 0) {
    chunks.push(currentChunk)
  }

  return chunks.join('\r\n ')
}

/**
 * Builds a Google Calendar template URL for a given part.
 */
export function googleCalendarUrl(part: Part, ctx: CalendarContext): string {
  const label = resolveText(part.label, { doc: ctx.doc, locale: ctx.locale })
  const title = resolveText(ctx.doc.event.title, { doc: ctx.doc, locale: ctx.locale })
  const text = `${label} — ${title}`

  const startStr = formatTashkentCompact(part.start)
  const endIso = part.end ?? new Date(Date.parse(part.start) + DEFAULT_PART_DURATION_MIN * 60 * 1000).toISOString()
  const endStr = formatTashkentCompact(endIso)
  const dates = `${startStr}/${endStr}`

  const venueName = pickText(part.venue.name, ctx.locale, ctx.doc.defaultLocale)
  const venueAddr = pickText(part.venue.address, ctx.locale, ctx.doc.defaultLocale)
  const location = `${venueName}, ${venueAddr}`

  let url = `https://calendar.google.com/calendar/render?action=TEMPLATE`
    + `&text=${encodeURIComponent(text)}`
    + `&dates=${encodeURIComponent(dates)}`
    + `&ctz=${encodeURIComponent('Asia/Tashkent')}`
    + `&location=${encodeURIComponent(location)}`

  if (ctx.details) {
    url += `&details=${encodeURIComponent(ctx.details)}`
  }

  return url
}

/**
 * Builds an RFC 5545 compliant iCalendar (.ics) string.
 */
export function buildIcs(input: BuildIcsInput): string {
  const { doc, locale, parts, uidBase, now, sequence = 0, url } = input
  const dtstamp = formatUtcCompact(now)

  const lines: string[] = [
    'BEGIN:VCALENDAR',
    'VERSION:2.0',
    'PRODID:-//Taklifnoma//Invitation//EN',
    'CALSCALE:GREGORIAN',
    'METHOD:PUBLISH',
    'BEGIN:VTIMEZONE',
    'TZID:Asia/Tashkent',
    'BEGIN:STANDARD',
    'DTSTART:19700101T000000',
    'TZOFFSETFROM:+0500',
    'TZOFFSETTO:+0500',
    'TZNAME:+05',
    'END:STANDARD',
    'END:VTIMEZONE',
  ]

  for (const part of parts) {
    const label = resolveText(part.label, { doc, locale })
    const title = resolveText(doc.event.title, { doc, locale })
    const summary = `${label} — ${title}`

    const startLocal = formatTashkentCompact(part.start)
    const endIso = part.end ?? new Date(Date.parse(part.start) + DEFAULT_PART_DURATION_MIN * 60 * 1000).toISOString()
    const endLocal = formatTashkentCompact(endIso)

    const venueName = pickText(part.venue.name, locale, doc.defaultLocale)
    const venueAddr = pickText(part.venue.address, locale, doc.defaultLocale)
    const location = `${venueName}, ${venueAddr}`

    lines.push('BEGIN:VEVENT')
    lines.push(`UID:${uidBase}-${part.id}@taklifnoma`)
    lines.push(`DTSTAMP:${dtstamp}`)
    lines.push(`SEQUENCE:${sequence}`)
    lines.push(`DTSTART;TZID=Asia/Tashkent:${startLocal}`)
    lines.push(`DTEND;TZID=Asia/Tashkent:${endLocal}`)
    lines.push(`SUMMARY:${escapeIcsText(summary)}`)
    lines.push(`LOCATION:${escapeIcsText(location)}`)

    if (part.venue.geo) {
      const lat = formatCoord(part.venue.geo.lat)
      const lon = formatCoord(part.venue.geo.lon)
      lines.push(`GEO:${lat};${lon}`)
    }

    if (url) {
      lines.push(`URL:${escapeIcsText(url)}`)
    }

    lines.push('END:VEVENT')
  }

  lines.push('END:VCALENDAR')

  return lines.map(foldIcsLine).join('\r\n') + '\r\n'
}
