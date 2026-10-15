import type { LocalizedText } from '../schema/index.js'

const VALID_LOCALES = new Set(['uz-Latn', 'uz-Cyrl', 'ru', 'en'])

export function isLocalizedText(obj: unknown): obj is LocalizedText {
  if (typeof obj !== 'object' || obj === null || Array.isArray(obj)) {
    return false
  }
  const keys = Object.keys(obj)
  if (keys.length === 0) {
    return false
  }
  for (const k of keys) {
    if (!VALID_LOCALES.has(k)) {
      return false
    }
    if (typeof (obj as Record<string, unknown>)[k] !== 'string') {
      return false
    }
  }
  return true
}

export type WalkPath = (string | number)[]
export type LocalizedTextCallback = (path: WalkPath, value: LocalizedText) => void

export function forEachLocalizedText(doc: unknown, cb: LocalizedTextCallback): void {
  function walk(current: unknown, path: WalkPath): void {
    if (typeof current !== 'object' || current === null) {
      return
    }

    if (isLocalizedText(current)) {
      cb(path, current)
      return
    }

    if (Array.isArray(current)) {
      for (let i = 0; i < current.length; i++) {
        walk(current[i], [...path, i])
      }
      return
    }

    for (const key of Object.keys(current)) {
      walk((current as Record<string, unknown>)[key], [...path, key])
    }
  }

  walk(doc, [])
}
