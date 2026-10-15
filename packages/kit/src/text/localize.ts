import type { Locale, LocalizedText } from '../schema/index.js'
import { cyrlToLatn, latnToCyrl } from './translit.js'

export const GUEST_FALLBACK: Record<Locale, string> = {
  'uz-Latn': 'aziz mehmon',
  'uz-Cyrl': 'азиз меҳмон',
  'ru': 'дорогой гость',
  'en': 'dear guest',
}

function getNonEmpty(val: string | undefined): string | null {
  if (val === undefined) return null
  const trimmed = val.trim()
  return trimmed.length > 0 ? val : null
}

/**
 * Picks a localized string using the fallback chain:
 * 1. exact locale
 * 2. if locale is uz-Cyrl: latnToCyrl(text['uz-Latn'])
 * 3. if locale is uz-Latn: cyrlToLatn(text['uz-Cyrl'])
 * 4. defaultLocale
 * 5. first non-empty in [uz-Latn, uz-Cyrl, ru, en]
 * 6. ''
 */
export function pickText(
  text: LocalizedText | undefined,
  locale: Locale,
  defaultLocale: Locale,
): string {
  if (!text) {
    return ''
  }

  // 1. exact locale
  const exact = getNonEmpty(text[locale])
  if (exact !== null) {
    return exact
  }

  // 2. uz-Cyrl fallback from uz-Latn
  if (locale === 'uz-Cyrl') {
    const latn = getNonEmpty(text['uz-Latn'])
    if (latn !== null) {
      return latnToCyrl(latn)
    }
  }

  // 3. uz-Latn fallback from uz-Cyrl
  if (locale === 'uz-Latn') {
    const cyrl = getNonEmpty(text['uz-Cyrl'])
    if (cyrl !== null) {
      return cyrlToLatn(cyrl)
    }
  }

  // 4. defaultLocale
  const def = getNonEmpty(text[defaultLocale])
  if (def !== null) {
    return def
  }

  // 5. first non-empty in order uz-Latn, uz-Cyrl, ru, en
  const searchOrder: Locale[] = ['uz-Latn', 'uz-Cyrl', 'ru', 'en']
  for (const loc of searchOrder) {
    const val = getNonEmpty(text[loc])
    if (val !== null) {
      return val
    }
  }

  // 6. fallback
  return ''
}
