import { parseCandidate } from '../document/bindings.js'
import { formatDate, formatDateTime, formatTime, formatWeekday } from '../datetime/format.js'
import type { InvitationDocument, Locale, LocalizedText } from '../schema/index.js'
import { GUEST_FALLBACK, pickText } from '../text/localize.js'

export interface ResolveContext {
  doc: InvitationDocument
  locale: Locale
  guestName?: string
}

const CANDIDATE_REGEX = /\{[^{}\n]{0,64}\}/g

function formatDateField(
  iso: string,
  format: string | undefined,
  defaultFormat: 'date' | 'datetime',
  locale: Locale,
): string {
  const fmt = format ?? defaultFormat
  switch (fmt) {
    case 'date':
      return formatDate(iso, locale)
    case 'time':
      return formatTime(iso)
    case 'weekday':
      return formatWeekday(iso, locale)
    case 'datetime':
      return formatDateTime(iso, locale)
    default:
      return ''
  }
}

/**
 * Resolves localized text with bindings into plain text.
 * Never produces HTML. Broken or malformed bindings are left unchanged.
 */
export function resolveText(
  text: LocalizedText | undefined,
  ctx: ResolveContext,
): string {
  const template = pickText(text, ctx.locale, ctx.doc.defaultLocale)
  if (!template) {
    return ''
  }

  return template.replace(CANDIDATE_REGEX, (raw) => {
    const parsed = parseCandidate(raw)
    if (!parsed) {
      return raw
    }

    const { path, format } = parsed

    if (path === 'guest') {
      const trimmed = ctx.guestName ? ctx.guestName.trim() : ''
      return trimmed.length > 0 ? trimmed : GUEST_FALLBACK[ctx.locale]
    }

    if (path === 'date') {
      const firstPart = ctx.doc.event.parts[0]
      if (!firstPart) {
        return ''
      }
      return formatDateField(firstPart.start, format, 'date', ctx.locale)
    }

    if (path === 'event.title') {
      return pickText(ctx.doc.event.title, ctx.locale, ctx.doc.defaultLocale)
    }

    if (path.startsWith('people.')) {
      const role = path.slice('people.'.length)
      const person = ctx.doc.event.people.find(p => p.role === role)
      return person ? pickText(person.name, ctx.locale, ctx.doc.defaultLocale) : ''
    }

    if (path.startsWith('hosts.')) {
      const side = path.slice('hosts.'.length)
      const host = ctx.doc.event.hosts?.find(h => h.side === side)
      return host ? pickText(host.label, ctx.locale, ctx.doc.defaultLocale) : ''
    }

    if (path.startsWith('part.')) {
      const segments = path.slice('part.'.length).split('.')
      const partId = segments[0]
      const prop = segments[1]
      const part = ctx.doc.event.parts.find(p => p.id === partId)
      if (!part) {
        return ''
      }

      switch (prop) {
        case 'label':
          return pickText(part.label, ctx.locale, ctx.doc.defaultLocale)
        case 'venue':
          return pickText(part.venue.name, ctx.locale, ctx.doc.defaultLocale)
        case 'address':
          return pickText(part.venue.address, ctx.locale, ctx.doc.defaultLocale)
        case 'start':
          return formatDateField(part.start, format, 'datetime', ctx.locale)
        case 'end':
          return part.end ? formatDateField(part.end, format, 'datetime', ctx.locale) : ''
        default:
          return ''
      }
    }

    return raw
  })
}
