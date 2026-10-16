import { describe, expect, it } from 'vitest'
import { UI_STRINGS } from '../src/render/ui-strings.js'

describe('uz-Latn UI strings apostrophe validation', () => {
  it('contains no ASCII single quote or curly quotes in uz-Latn strings', () => {
    const uzStrings = UI_STRINGS['uz-Latn']
    const forbiddenPattern = /['‘’]/

    for (const [key, value] of Object.entries(uzStrings)) {
      expect(
        value,
        `UI string for key "${key}" contains forbidden quote: "${value}" (should use ʻ U+02BB or ʼ U+02BC)`,
      ).not.toMatch(forbiddenPattern)
    }
  })
})
