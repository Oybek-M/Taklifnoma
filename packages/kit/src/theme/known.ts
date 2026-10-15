import type { ValidateContext } from '../document/validate.js'
import { FONT_REGISTRY } from './fonts.js'
import { ORNAMENTS } from './ornaments.js'
import { PRESETS } from './presets.js'

export const KNOWN_FONTS: ReadonlySet<string> = new Set(FONT_REGISTRY.map(font => font.id))
export const KNOWN_PRESETS: ReadonlySet<string> = new Set(PRESETS.map(preset => preset.id))
export const KNOWN_ORNAMENTS: ReadonlySet<string> = new Set(Object.keys(ORNAMENTS))

export function getValidateContext(): ValidateContext {
  return {
    knownFonts: KNOWN_FONTS,
    knownPresets: KNOWN_PRESETS,
    knownOrnaments: KNOWN_ORNAMENTS,
  }
}
