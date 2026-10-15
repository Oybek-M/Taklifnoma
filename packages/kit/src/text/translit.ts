import { APOSTROPHES } from './apostrophe.js'

export interface TranslitTable {
  singleLatnToCyrl: Record<string, string>
  singleCyrlToLatn: Record<string, string>
}

const DEFAULT_SINGLE_LATN_TO_CYRL: Record<string, string> = {
  a: 'а',
  b: 'б',
  d: 'д',
  f: 'ф',
  g: 'г',
  h: 'ҳ',
  i: 'и',
  j: 'ж',
  k: 'к',
  l: 'л',
  m: 'м',
  n: 'н',
  o: 'о',
  p: 'п',
  q: 'қ',
  r: 'р',
  s: 'с',
  t: 'т',
  u: 'у',
  v: 'в',
  x: 'х',
  y: 'й',
  z: 'з',
}

const DEFAULT_SINGLE_CYRL_TO_LATN: Record<string, string> = {
  а: 'a',
  б: 'b',
  в: 'v',
  г: 'g',
  д: 'd',
  ж: 'j',
  з: 'z',
  и: 'i',
  й: 'y',
  к: 'k',
  л: 'l',
  м: 'm',
  н: 'n',
  о: 'o',
  п: 'p',
  р: 'r',
  с: 's',
  т: 't',
  у: 'u',
  ф: 'f',
  х: 'x',
  ҳ: 'h',
  ч: 'ch',
  ш: 'sh',
  щ: 'sh',
  қ: 'q',
  ц: 'ts',
  ы: 'i',
  э: 'e',
}

const APOSTROPHE_SET = new Set<string>(APOSTROPHES)

function isApostrophe(char: string | undefined): boolean {
  return char !== undefined && APOSTROPHE_SET.has(char)
}

function isLatnVowel(char: string | undefined): boolean {
  if (!char) return false
  const lower = char.toLowerCase()
  return lower === 'a' || lower === 'e' || lower === 'i' || lower === 'o' || lower === 'u' || lower === 'ö'
}

function isCyrlVowel(char: string | undefined): boolean {
  if (!char) return false
  const lower = char.toLowerCase()
  return (
    lower === 'а'
    || lower === 'е'
    || lower === 'ё'
    || lower === 'и'
    || lower === 'о'
    || lower === 'у'
    || lower === 'ў'
    || lower === 'э'
    || lower === 'ю'
    || lower === 'я'
  )
}

function isAlpha(char: string | undefined): boolean {
  if (!char) return false
  return /^[a-zA-Z\u0400-\u04FFşçöğŞÇÖĞ]$/.test(char)
}

function isWordAllCaps(text: string, index: number): boolean {
  // Find start and end of current word
  let start = index
  while (start > 0 && isAlpha(text[start - 1])) {
    start--
  }
  let end = index
  while (end < text.length && isAlpha(text[end])) {
    end++
  }

  let letterCount = 0
  for (let i = start; i < end; i++) {
    const ch = text[i]
    if (ch && isAlpha(ch)) {
      letterCount++
      if (ch === ch.toLowerCase() && ch !== ch.toUpperCase()) {
        return false
      }
    }
  }
  return letterCount >= 2
}

export function createTransliterator(customTable?: Partial<TranslitTable>) {
  const singleLatn = { ...DEFAULT_SINGLE_LATN_TO_CYRL, ...(customTable?.singleLatnToCyrl ?? {}) }
  const singleCyrl = { ...DEFAULT_SINGLE_CYRL_TO_LATN, ...(customTable?.singleCyrlToLatn ?? {}) }

  function latnToCyrl(text: string): string {
    let result = ''
    let prevChar = ''

    for (let i = 0; i < text.length;) {
      const ch = text[i]!
      const next1 = text[i + 1]
      const next2 = text[i + 2]
      const lower = ch.toLowerCase()
      const next1Lower = next1 ? next1.toLowerCase() : ''
      const isWordStart = i === 0 || !isAlpha(prevChar)
      const isAllCaps = isWordAllCaps(text, i)
      const isUpper = ch !== lower

      // Rule 9: Reform letters
      if (lower === 'ş') {
        result += isUpper ? 'Ш' : 'ш'
        prevChar = ch
        i++
        continue
      }
      if (lower === 'ç') {
        result += isUpper ? 'Ч' : 'ч'
        prevChar = ch
        i++
        continue
      }
      if (lower === 'ö') {
        result += isUpper ? 'Ў' : 'ў'
        prevChar = ch
        i++
        continue
      }
      if (lower === 'ğ') {
        result += isUpper ? 'Ғ' : 'ғ'
        prevChar = ch
        i++
        continue
      }

      // Rule 2: o' -> ў and g' -> ғ (before yo)
      if ((lower === 'o' || lower === 'g') && isApostrophe(next1)) {
        const cyrl = lower === 'o' ? (isUpper ? 'Ў' : 'ў') : isUpper ? 'Ғ' : 'ғ'
        result += cyrl
        prevChar = lower === 'o' ? 'ў' : 'ғ'
        i += 2
        continue
      }

      // Rule 3: s'h -> сҳ (apostrophe dropped)
      if (lower === 's' && isApostrophe(next1) && next2 && next2.toLowerCase() === 'h') {
        const cS = isUpper ? 'С' : 'с'
        const cH = isAllCaps || (next2 !== next2.toLowerCase()) ? 'Ҳ' : 'ҳ'
        result += cS + cH
        prevChar = next2
        i += 3
        continue
      }

      // Rule 3: sh -> ш, ch -> ч
      if (lower === 's' && next1Lower === 'h') {
        result += isUpper ? 'Ш' : 'ш'
        prevChar = next1 ?? ''
        i += 2
        continue
      }
      if (lower === 'c' && next1Lower === 'h') {
        result += isUpper ? 'Ч' : 'ч'
        prevChar = next1 ?? ''
        i += 2
        continue
      }

      // Rule 4 & 5: y + vowel (yo, yu, ya, ye)
      if (lower === 'y') {
        // If followed by o' (which is ў), y becomes й
        if (next1Lower === 'o' && isApostrophe(next2)) {
          result += isUpper ? 'Й' : 'й'
          prevChar = ch
          i++
          continue
        }

        if (next1Lower === 'o') {
          result += isUpper ? 'Ё' : 'ё'
          prevChar = next1 ?? ''
          i += 2
          continue
        }
        if (next1Lower === 'u') {
          result += isUpper ? 'Ю' : 'ю'
          prevChar = next1 ?? ''
          i += 2
          continue
        }
        if (next1Lower === 'a') {
          result += isUpper ? 'Я' : 'я'
          prevChar = next1 ?? ''
          i += 2
          continue
        }
        if (next1Lower === 'e') {
          // Rule 5: ye -> е at word start or after vowel. Elsewhere й + е
          if (isWordStart || isLatnVowel(prevChar)) {
            result += isUpper ? 'Е' : 'е'
          }
          else {
            const cY = isUpper ? 'Й' : 'й'
            const cE = isAllCaps ? 'Е' : 'е'
            result += cY + cE
          }
          prevChar = next1 ?? ''
          i += 2
          continue
        }
      }

      // Rule 6: e -> э at start of word or after vowel. Elsewhere е.
      if (lower === 'e') {
        if (isWordStart || isLatnVowel(prevChar)) {
          result += isUpper ? 'Э' : 'э'
        }
        else {
          result += isUpper ? 'Е' : 'е'
        }
        prevChar = ch
        i++
        continue
      }

      // Rule 7: Any other apostrophe -> ъ
      if (isApostrophe(ch)) {
        result += 'ъ'
        prevChar = ch
        i++
        continue
      }

      // Rule 8: Single letter transliteration
      const mapped = singleLatn[lower]
      if (mapped) {
        result += isUpper ? mapped.toUpperCase() : mapped
        prevChar = ch
        i++
        continue
      }

      // Non-letters / unmapped pass through unchanged
      result += ch
      prevChar = ch
      i++
    }

    return result
  }

  function cyrlToLatn(text: string): string {
    let result = ''
    let prevChar = ''

    for (let i = 0; i < text.length;) {
      const ch = text[i]!
      const next1 = text[i + 1]
      const lower = ch.toLowerCase()
      const next1Lower = next1 ? next1.toLowerCase() : ''
      const isWordStart = i === 0 || !isAlpha(prevChar)
      const isAllCaps = isWordAllCaps(text, i)
      const isUpper = ch !== lower

      // Rule: с followed by ҳ -> sʼh
      if (lower === 'с' && next1Lower === 'ҳ') {
        const s = isUpper ? 'S' : 's'
        const h = isAllCaps || (next1 !== undefined && next1 !== next1.toLowerCase()) ? 'H' : 'h'
        result += `${s}\u02BC${h}`
        prevChar = next1 ?? ''
        i += 2
        continue
      }

      // Rule: ў -> oʻ and ғ -> gʻ
      if (lower === 'ў') {
        const base = isUpper ? 'O' : 'o'
        result += `${base}\u02BB`
        prevChar = 'o'
        i++
        continue
      }
      if (lower === 'ғ') {
        const base = isUpper ? 'G' : 'g'
        result += `${base}\u02BB`
        prevChar = 'g'
        i++
        continue
      }

      // Rule: ъ -> ʼ (U+02BC). ь is dropped.
      if (lower === 'ъ') {
        result += '\u02BC'
        prevChar = 'ъ'
        i++
        continue
      }
      if (lower === 'ь') {
        prevChar = 'ь'
        i++
        continue
      }

      // Rule: е -> ye at word start, after vowel, or after ъ/ь. Elsewhere e.
      if (lower === 'е') {
        const prevLower = prevChar.toLowerCase()
        const afterVowelOrHard = isWordStart || isCyrlVowel(prevChar) || prevLower === 'ъ' || prevLower === 'ь'
        if (afterVowelOrHard) {
          if (isAllCaps) {
            result += 'YE'
          }
          else if (isUpper) {
            result += 'Ye'
          }
          else {
            result += 'ye'
          }
        }
        else {
          result += isUpper ? 'E' : 'e'
        }
        prevChar = ch
        i++
        continue
      }

      // Rule: digraphs ё, ю, я, ц, щ, ч, ш
      const digraphMap: Record<string, string> = {
        ё: 'yo',
        ю: 'yu',
        я: 'ya',
        ц: 'ts',
        щ: 'sh',
        ч: 'ch',
        ш: 'sh',
      }
      const digraph = digraphMap[lower]
      if (digraph) {
        if (isAllCaps) {
          result += digraph.toUpperCase()
        }
        else if (isUpper) {
          result += digraph[0]!.toUpperCase() + digraph.slice(1)
        }
        else {
          result += digraph
        }
        prevChar = ch
        i++
        continue
      }

      // Single Cyrillic letters
      const mapped = singleCyrl[lower]
      if (mapped) {
        result += isUpper ? mapped.toUpperCase() : mapped
        prevChar = ch
        i++
        continue
      }

      // Non-letters / unmapped
      result += ch
      prevChar = ch
      i++
    }

    return result
  }

  return { latnToCyrl, cyrlToLatn }
}

const defaultTransliterator = createTransliterator()
export const latnToCyrl = defaultTransliterator.latnToCyrl
export const cyrlToLatn = defaultTransliterator.cyrlToLatn
