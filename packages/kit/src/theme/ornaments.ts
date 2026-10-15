import type { LocalizedText } from '../schema/index.js'

export interface Ornament {
  label: LocalizedText
  svg: string
}

// Left half of the islimi divider (x from 0 to 120). The right half is its mirror image.
const ISLIMI_HALF = [
  '<circle cx="5" cy="16" r="2"/>',
  '<rect x="8" y="15.5" width="52" height="1"/>',
  '<path d="M60 16C64 9 72 6 80 8C74 10 68 12 60 16Z"/>',
  '<path d="M60 16C64 23 72 26 80 24C74 22 68 20 60 16Z"/>',
  '<path fill-rule="evenodd" d="M86 10a4 4 0 1 1-8 0a4 4 0 1 1 8 0ZM84.5 10a2.5 2.5 0 1 0-5 0a2.5 2.5 0 1 0 5 0Z"/>',
  '<path fill-rule="evenodd" d="M86 22a4 4 0 1 1-8 0a4 4 0 1 1 8 0ZM84.5 22a2.5 2.5 0 1 0-5 0a2.5 2.5 0 1 0 5 0Z"/>',
  '<rect x="80" y="15.5" width="8" height="1"/>',
  '<path d="M88 16C92 12 98 11 104 13C99 14 93 15 88 16Z"/>',
  '<path d="M88 16C92 20 98 21 104 19C99 18 93 17 88 16Z"/>',
  '<rect x="104" y="15.5" width="8" height="1"/>',
].join('')

const ISLIMI_CENTER
  = '<path fill-rule="evenodd" d="M120 6L128 16L120 26L112 16ZM120 11L123.5 16L120 21L116.5 16Z"/>'

const ISLIMI_SVG = [
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 240 32" fill="currentColor" aria-hidden="true" focusable="false">',
  ISLIMI_HALF,
  '<g transform="matrix(-1 0 0 1 240 0)">',
  ISLIMI_HALF,
  '</g>',
  ISLIMI_CENTER,
  '</svg>',
].join('')

// Eight-point star flanked by diamonds and hexagons, symmetrical around x = 120.
const GIRIH_SVG = [
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 240 32" fill="currentColor" aria-hidden="true" focusable="false">',
  '<path fill-rule="evenodd" d="M130.61 26.61L109.39 26.61L109.39 5.39L130.61 5.39ZM135 16L120 31L105 16L120 1Z"/>',
  '<path d="M125.08 18.1L122.1 21.08L117.9 21.08L114.92 18.1L114.92 13.9L117.9 10.92L122.1 10.92L125.08 13.9Z"/>',
  '<path fill-rule="evenodd" d="M91 16L84 23L77 16L84 9ZM87.15 16L84 19.15L80.85 16L84 12.85Z"/>',
  '<path fill-rule="evenodd" d="M64 16L61 21.2L55 21.2L52 16L55 10.8L61 10.8ZM60.7 16L59.35 18.34L56.65 18.34L55.3 16L56.65 13.66L59.35 13.66Z"/>',
  '<path fill-rule="evenodd" d="M39 16L34 21L29 16L34 11ZM36.25 16L34 18.25L31.75 16L34 13.75Z"/>',
  '<rect x="91" y="15.5" width="14" height="1"/>',
  '<rect x="64" y="15.5" width="13" height="1"/>',
  '<rect x="39" y="15.5" width="13" height="1"/>',
  '<rect x="10" y="15.5" width="19" height="1"/>',
  '<circle cx="6" cy="16" r="2"/>',
  '<path fill-rule="evenodd" d="M163 16L156 23L149 16L156 9ZM159.15 16L156 19.15L152.85 16L156 12.85Z"/>',
  '<path fill-rule="evenodd" d="M188 16L185 21.2L179 21.2L176 16L179 10.8L185 10.8ZM184.7 16L183.35 18.34L180.65 18.34L179.3 16L180.65 13.66L183.35 13.66Z"/>',
  '<path fill-rule="evenodd" d="M211 16L206 21L201 16L206 11ZM208.25 16L206 18.25L203.75 16L206 13.75Z"/>',
  '<rect x="135" y="15.5" width="14" height="1"/>',
  '<rect x="163" y="15.5" width="13" height="1"/>',
  '<rect x="188" y="15.5" width="13" height="1"/>',
  '<rect x="211" y="15.5" width="19" height="1"/>',
  '<circle cx="234" cy="16" r="2"/>',
  '</svg>',
].join('')

export const ORNAMENTS: Record<string, Ornament> = {
  'islimi-1': {
    label: {
      'uz-Latn': 'Islimi naqsh',
      'uz-Cyrl': 'Ислими нақш',
      'ru': 'Узор ислими',
      'en': 'Islimi scroll',
    },
    svg: ISLIMI_SVG,
  },
  'girih-1': {
    label: {
      'uz-Latn': 'Girih naqsh',
      'uz-Cyrl': 'Гирих нақш',
      'ru': 'Узор гирих',
      'en': 'Girih star',
    },
    svg: GIRIH_SVG,
  },
}
