import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { forEachLocalizedText, isLocalizedText } from '../src/document/walk.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)
const kitRoot = path.resolve(__dirname, '..')

describe('Walker', () => {
  it('isLocalizedText identifies valid localized texts', () => {
    expect(isLocalizedText({ 'uz-Latn': 'Salom' })).toBe(true)
    expect(isLocalizedText({ 'uz-Latn': 'Salom', 'ru': 'Привет' })).toBe(true)
    expect(isLocalizedText({})).toBe(false)
    expect(isLocalizedText({ foo: 'bar' })).toBe(false)
    expect(isLocalizedText({ 'uz-Latn': 123 })).toBe(false)
    expect(isLocalizedText(null)).toBe(false)
    expect(isLocalizedText(['uz-Latn'])).toBe(false)
  })

  it('visits all localized texts in minimal document', () => {
    const minDoc = JSON.parse(
      fs.readFileSync(path.join(kitRoot, 'test/golden/v1-minimal.json'), 'utf-8'),
    )
    const visited: string[] = []

    forEachLocalizedText(minDoc, (path, value) => {
      visited.push(path.join('.'))
      expect(isLocalizedText(value)).toBe(true)
    })

    expect(visited).toContain('event.title')
    expect(visited).toContain('event.people.0.name')
    expect(visited).toContain('event.people.1.name')
    expect(visited).toContain('event.parts.0.label')
    expect(visited).toContain('event.parts.0.venue.name')
    expect(visited).toContain('event.parts.0.venue.address')
    expect(visited).toContain('sections.0.props.title')
  })

  it('visits all localized texts in full document', () => {
    const fullDoc = JSON.parse(
      fs.readFileSync(path.join(kitRoot, 'test/golden/v1-full.json'), 'utf-8'),
    )
    const visitedPaths: string[] = []

    forEachLocalizedText(fullDoc, (path) => {
      visitedPaths.push(path.join('.'))
    })

    expect(visitedPaths.length).toBeGreaterThanOrEqual(15)
    expect(visitedPaths).toContain('event.title')
    expect(visitedPaths).toContain('cover.buttonText')
    expect(visitedPaths).toContain('sections.2.props.body')
    expect(visitedPaths).toContain('seo.ogTitle')
  })
})
