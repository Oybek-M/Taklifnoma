import { describe, expect, it } from 'vitest'
import { parseBindings, validateBindings } from '../src/document/bindings.js'

describe('Bindings', () => {
  const validStrings = [
    '{guest}',
    '{date}',
    '{date|date}',
    '{date|time}',
    '{date|weekday}',
    '{date|datetime}',
    '{event.title}',
    '{people.groom}',
    '{people.bride}',
    '{hosts.groom}',
    '{hosts.bride}',
    '{hosts.host}',
    '{part.kechki.label}',
    '{part.kechki.start|date}',
    '{part.kechki.end|time}',
    '{part.kechki.venue}',
    '{part.kechki.address}',
    'Hurmatli {guest}, sizni {event.title} to\'yiga taklif etamiz!',
  ]

  const invalidStrings = [
    '{',
    '}',
    '{guest',
    'guest}',
    '{guest{date}}',
    '{}',
    '{unknown}',
    '{people.friend}',
    '{hosts.parents}',
    '{event.title|date}',
    '{people.groom|time}',
    '{part.kechki.venue|date}',
    '{date|bad_format}',
    '{part..label}',
    '{part.BAD_UPPER.label}',
    '{part.kechki.unknown_prop}',
    `{${'a'.repeat(70)}}`,
    '{guest\n}',
  ]

  it('has at least 12 valid strings and all parse without throwing', () => {
    expect(validStrings.length).toBeGreaterThanOrEqual(12)
    for (const str of validStrings) {
      expect(() => parseBindings(str)).not.toThrow()
    }
  })

  it('has at least 12 invalid strings and all throw in parseBindings', () => {
    expect(invalidStrings.length).toBeGreaterThanOrEqual(12)
    for (const str of invalidStrings) {
      expect(() => parseBindings(str)).toThrow()
    }
  })

  it('validateBindings returns empty array for valid bindings', () => {
    const partIds = new Set(['kechki'])
    for (const str of validStrings) {
      const issues = validateBindings(str, partIds)
      expect(issues).toEqual([])
    }
  })

  it('validateBindings returns DOC_BINDING_INVALID for invalid bindings', () => {
    const partIds = new Set(['kechki'])
    for (const str of invalidStrings) {
      const issues = validateBindings(str, partIds)
      expect(issues.length).toBeGreaterThan(0)
      expect(issues.some(i => i.code === 'DOC_BINDING_INVALID')).toBe(true)
    }
  })

  it('validateBindings returns DOC_PART_REF_UNKNOWN for unknown part reference', () => {
    const partIds = new Set(['nahor'])
    const issues = validateBindings('{part.kechki.start|time}', partIds)
    expect(issues).toEqual([
      {
        code: 'DOC_PART_REF_UNKNOWN',
        raw: '{part.kechki.start|time}',
      },
    ])
  })

  it('parseBindings correctly extracts metadata', () => {
    const text = 'Salom {guest}! Boshlanishi: {part.tuy.start|time}.'
    const parsed = parseBindings(text)
    expect(parsed).toEqual([
      {
        raw: '{guest}',
        index: 6,
        path: 'guest',
      },
      {
        raw: '{part.tuy.start|time}',
        index: 28,
        path: 'part.tuy.start',
        format: 'time',
      },
    ])
  })
})
