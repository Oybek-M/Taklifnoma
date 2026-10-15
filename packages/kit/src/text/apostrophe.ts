export const APOSTROPHES = ['\'', '‘', '’', 'ʻ', 'ʼ', '`', '´'] as const
export type ApostropheChar = (typeof APOSTROPHES)[number]

const APOSTROPHE_REGEX = /['‘’ʻʼ`´]/g
const APOSTROPHE_SET = new Set<string>(APOSTROPHES)

/**
 * Normalizes all apostrophe variants to ASCII single quote U+0027.
 * For search and slug comparison, never for display.
 */
export function normalizeApostrophes(s: string): string {
  return s.replace(APOSTROPHE_REGEX, '\'')
}

/**
 * Replaces apostrophes after o/g/O/G with okina U+02BB,
 * and all other apostrophes (tutuq belgisi) with U+02BC.
 */
export function suggestOkinaFix(s: string): string {
  let result = ''
  for (let i = 0; i < s.length; i++) {
    const ch = s[i]!
    if (APOSTROPHE_SET.has(ch)) {
      const prev = s[i - 1]
      const prevLower = prev ? prev.toLowerCase() : ''
      if (prevLower === 'o' || prevLower === 'g') {
        result += '\u02BB'
      }
      else {
        result += '\u02BC'
      }
    }
    else {
      result += ch
    }
  }
  return result
}
