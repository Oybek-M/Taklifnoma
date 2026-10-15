export type FontRole = 'display' | 'body' | 'script'
export type FontFallback = 'serif' | 'sans-serif'
export type FontSubset = 'latin' | 'latin-ext' | 'cyrillic' | 'cyrillic-ext'

export interface FontCoverage {
  /** Both U+02BB and U+02BC (the Uzbek Latin okina and tutuq belgisi) are present. */
  uzLatnOkina: boolean
  /** Ў ў Қ қ Ғ ғ Ҳ ҳ are present. */
  uzCyrl: boolean
  /** А–я and Ёё are present. */
  ru: boolean
}

export interface FontEntry {
  id: string
  family: string
  /** Fontsource npm package that ships the files. */
  pkg: string
  weights: readonly number[]
  fallback: FontFallback
  roles: readonly FontRole[]
  /** Measured against the shipped files; the font tests keep it honest. */
  coverage: FontCoverage
}

export const FONT_SUBSETS: readonly FontSubset[] = ['latin', 'latin-ext', 'cyrillic', 'cyrillic-ext']

/** Official Fontsource `unicode-range` values for each subset. */
export const FONT_UNICODE_RANGES: Readonly<Record<FontSubset, string>> = {
  'latin': 'U+0000-00FF,U+0131,U+0152-0153,U+02BB-02BC,U+02C6,U+02DA,U+02DC,U+0304,U+0308,U+0329,U+2000-206F,U+20AC,U+2122,U+2191,U+2193,U+2212,U+2215,U+FEFF,U+FFFD',
  'latin-ext': 'U+0100-02BA,U+02BD-02C5,U+02C7-02CC,U+02CE-02D7,U+02DD-02FF,U+0304,U+0308,U+0329,U+1D00-1DBF,U+1E00-1E9F,U+1EF2-1EFF,U+2020,U+20A0-20AB,U+20AD-20C0,U+2113,U+2C60-2C7F,U+A720-A7FF',
  'cyrillic': 'U+0301,U+0400-045F,U+0490-0491,U+04B0-04B1,U+2116',
  'cyrillic-ext': 'U+0460-052F,U+1C80-1C8A,U+20B4,U+2DE0-2DFF,U+A640-A69F,U+FE2E-FE2F',
}

const FULL_COVERAGE: FontCoverage = { uzLatnOkina: true, uzCyrl: true, ru: true }

export const FONT_REGISTRY: readonly FontEntry[] = [
  {
    id: 'cormorant-garamond',
    family: 'Cormorant Garamond',
    pkg: '@fontsource/cormorant-garamond',
    weights: [500, 600],
    fallback: 'serif',
    roles: ['display'],
    coverage: { ...FULL_COVERAGE },
  },
  {
    id: 'eb-garamond',
    family: 'EB Garamond',
    pkg: '@fontsource/eb-garamond',
    weights: [400, 600],
    fallback: 'serif',
    roles: ['display'],
    coverage: { ...FULL_COVERAGE },
  },
  {
    id: 'lora',
    family: 'Lora',
    pkg: '@fontsource/lora',
    weights: [400, 600],
    fallback: 'serif',
    roles: ['display'],
    coverage: { ...FULL_COVERAGE },
  },
  {
    id: 'noto-serif',
    family: 'Noto Serif',
    pkg: '@fontsource/noto-serif',
    weights: [400, 600],
    fallback: 'serif',
    roles: ['display'],
    coverage: { ...FULL_COVERAGE },
  },
  {
    id: 'montserrat',
    family: 'Montserrat',
    pkg: '@fontsource/montserrat',
    weights: [400, 500],
    fallback: 'sans-serif',
    roles: ['body'],
    coverage: { ...FULL_COVERAGE },
  },
  {
    id: 'noto-sans',
    family: 'Noto Sans',
    pkg: '@fontsource/noto-sans',
    weights: [400, 500],
    fallback: 'sans-serif',
    roles: ['body'],
    coverage: { ...FULL_COVERAGE },
  },
  {
    id: 'inter',
    family: 'Inter',
    pkg: '@fontsource/inter',
    weights: [400, 500],
    fallback: 'sans-serif',
    roles: ['body'],
    coverage: { ...FULL_COVERAGE },
  },
]

export function getFont(id: string): FontEntry | undefined {
  return FONT_REGISTRY.find(font => font.id === id)
}

export interface FontFaceOptions {
  /** URL prefix the copied files are served from, without a trailing slash. */
  baseUrl: string
}

/** Builds `@font-face` rules for the given font ids; unknown ids are ignored. */
export function fontFaceCss(fontIds: readonly string[], options: FontFaceOptions): string {
  const baseUrl = options.baseUrl.replace(/\/+$/, '')
  const rules: string[] = []
  const seen = new Set<string>()

  for (const id of fontIds) {
    const font = getFont(id)
    if (!font || seen.has(id)) {
      continue
    }
    seen.add(id)

    for (const weight of font.weights) {
      for (const subset of FONT_SUBSETS) {
        rules.push([
          '@font-face {',
          `  font-family: '${font.family}';`,
          '  font-style: normal;',
          '  font-display: swap;',
          `  font-weight: ${weight};`,
          `  src: url(${baseUrl}/${font.id}/${weight}-${subset}.woff2) format('woff2');`,
          `  unicode-range: ${FONT_UNICODE_RANGES[subset]};`,
          '}',
        ].join('\n'))
      }
    }
  }

  return rules.join('\n')
}
