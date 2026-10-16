import type { InvitationDocument, Locale } from '@taklifnoma/kit'
import { formatDate, pickText, resolveText } from '@taklifnoma/kit'

export const MAX_GUEST_NAME_LENGTH = 40

/**
 * Sanitizes guest name from query parameter:
 * - string only
 * - trimmed
 * - maximum 40 characters
 * - control characters / script tags stripped
 */
export function sanitizeGuestName(raw?: unknown): string {
  if (typeof raw !== 'string') {
    return ''
  }

  // Strip tags and non-printable control characters
  const clean = raw
    .replace(/<[^>]*>/g, '')
    // eslint-disable-next-line no-control-regex
    .replace(/[\u0000-\u001F\u007F-\u009F]/g, '')
    .trim()

  return clean.slice(0, MAX_GUEST_NAME_LENGTH)
}

/**
 * Selects locale from request query parameter, falling back to doc.defaultLocale.
 */
export function selectLocale(
  requestedLang: unknown,
  locales: readonly string[] | undefined,
  defaultLocale: Locale = 'uz-Latn',
): Locale {
  if (
    typeof requestedLang === 'string'
    && locales
    && locales.includes(requestedLang)
  ) {
    return requestedLang as Locale
  }
  return defaultLocale
}

/**
 * Canonical URL strictly without `to` or `g` query parameters.
 */
export function buildCanonicalUrl(siteUrl: string, slug: string): string {
  const base = siteUrl.replace(/\/+$/, '')
  return `${base}/${encodeURIComponent(slug)}`
}

/**
 * Builds meta title: "<names> — <event title>".
 */
export function buildMetaTitle(doc: InvitationDocument, locale: Locale): string {
  const title = resolveText(doc.event.title, { doc, locale })
  const people = doc.event.people || []

  const names = people
    .map(p => pickText(p.name, locale, doc.defaultLocale))
    .filter(Boolean)

  let namesStr = ''
  if (names.length === 2) {
    const andWord = locale === 'ru'
      ? 'и'
      : locale === 'en'
        ? '&'
        : locale === 'uz-Cyrl'
          ? 'ва'
          : 'va'
    namesStr = `${names[0]} ${andWord} ${names[1]}`
  }
  else if (names.length > 0) {
    namesStr = names.join(', ')
  }

  return namesStr ? `${namesStr} — ${title}` : title
}

/**
 * Builds meta description: formatted date + venue city (T-011 utilities).
 */
export function buildMetaDescription(doc: InvitationDocument, locale: Locale): string {
  const firstPart = doc.event.parts?.[0]
  if (!firstPart) {
    return resolveText(doc.event.title, { doc, locale })
  }

  const dateStr = formatDate(firstPart.start, locale)
  const addr = pickText(firstPart.venue?.address, locale, doc.defaultLocale)
  const venue = pickText(firstPart.venue?.name, locale, doc.defaultLocale)
  const location = addr || venue || ''

  return location ? `${dateStr} · ${location}` : dateStr
}
