import type { InvitationDocument, Locale, Part } from '../schema/index.js'
import { resolveText } from '../bindings/resolve.js'
import { toTashkentParts } from '../datetime/tashkent.js'
import { formatCoord } from '../links/maps.js'
import { pickText } from '../text/localize.js'

export const DEFAULT_PART_DURATION_HOURS = 2

export interface BuildPartIcsOptions {
  uid: string
  part: Part
  doc: InvitationDocument
  locale?: Locale
  now?: number | Date
  pageUrl?: string
}

export function formatTashkentCompact(iso: string): string {
  const p = toTashkentParts(iso)
  const Y = String(p.year).padStart(4, '0')
  const M = String(p.month).padStart(2, '0')
  const D = String(p.day).padStart(2, '0')
  const h = String(p.hour).padStart(2, '0')
  const m = String(p.minute).padStart(2, '0')
  return `${Y}${M}${D}T${h}${m}00`
}

export function formatUtcCompact(dateOrMs?: number | Date): string {
  const d = dateOrMs instanceof Date
    ? dateOrMs
    : typeof dateOrMs === 'number'
      ? new Date(dateOrMs)
      : new Date()
  const Y = d.getUTCFullYear()
  const M = String(d.getUTCMonth() + 1).padStart(2, '0')
  const D = String(d.getUTCDate()).padStart(2, '0')
  const h = String(d.getUTCHours()).padStart(2, '0')
  const m = String(d.getUTCMinutes()).padStart(2, '0')
  const s = String(d.getUTCSeconds()).padStart(2, '0')
  return `${Y}${M}${D}T${h}${m}${s}Z`
}

export function escapeIcsText(s: string): string {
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
 * Builds an RFC 5545 compliant single-part iCalendar (.ics) string.
 */
export function buildPartIcs(options: BuildPartIcsOptions): string {
  const { uid, part, doc, locale = doc.defaultLocale, now, pageUrl } = options
  const dtstamp = formatUtcCompact(now)

  const label = resolveText(part.label, { doc, locale })
  const title = resolveText(doc.event.title, { doc, locale })
  const summary = label ? `${label} — ${title}` : title

  const startLocal = formatTashkentCompact(part.start)
  const endIso = part.end
    ?? new Date(Date.parse(part.start) + DEFAULT_PART_DURATION_HOURS * 60 * 60 * 1000).toISOString()
  const endLocal = formatTashkentCompact(endIso)

  const venueName = pickText(part.venue?.name, locale, doc.defaultLocale)
  const venueAddr = pickText(part.venue?.address, locale, doc.defaultLocale)
  const location = venueName && venueAddr
    ? `${venueName}, ${venueAddr}`
    : venueName || venueAddr || ''

  const landmark = pickText(part.venue?.landmark, locale, doc.defaultLocale)
  const descParts: string[] = []
  if (landmark) {
    descParts.push(landmark)
  }
  if (pageUrl) {
    descParts.push(pageUrl)
  }
  const description = descParts.join('\n')

  const lines: string[] = [
    'BEGIN:VCALENDAR',
    'VERSION:2.0',
    'PRODID:-//Taklifnoma//EN',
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
    'BEGIN:VEVENT',
    `UID:${uid}`,
    `DTSTAMP:${dtstamp}`,
    `DTSTART;TZID=Asia/Tashkent:${startLocal}`,
    `DTEND;TZID=Asia/Tashkent:${endLocal}`,
    `SUMMARY:${escapeIcsText(summary)}`,
  ]

  if (location) {
    lines.push(`LOCATION:${escapeIcsText(location)}`)
  }

  if (description) {
    lines.push(`DESCRIPTION:${escapeIcsText(description)}`)
  }

  if (part.venue?.geo) {
    const lat = formatCoord(part.venue.geo.lat)
    const lon = formatCoord(part.venue.geo.lon)
    lines.push(`GEO:${lat};${lon}`)
  }

  if (pageUrl) {
    lines.push(`URL:${escapeIcsText(pageUrl)}`)
  }

  lines.push('END:VEVENT')
  lines.push('END:VCALENDAR')

  return lines.map(foldIcsLine).join('\r\n') + '\r\n'
}
