import { describe, expect, it } from 'vitest'
import { CURRENT_SCHEMA_VERSION, migrateToCurrent } from '../src/document/migrate.js'

describe('Migrate', () => {
  it('CURRENT_SCHEMA_VERSION is 1', () => {
    expect(CURRENT_SCHEMA_VERSION).toBe(1)
  })

  it('returns document unchanged when schemaVersion is 1', () => {
    const doc = { schemaVersion: 1, foo: 'bar' }
    const migrated = migrateToCurrent(doc)
    expect(migrated).toBe(doc)
  })

  it('throws if input is not an object or null', () => {
    expect(() => migrateToCurrent(null)).toThrow()
    expect(() => migrateToCurrent('not an object')).toThrow()
  })

  it('throws if schemaVersion is missing or not a number', () => {
    expect(() => migrateToCurrent({})).toThrow(/missing a numeric schemaVersion/)
    expect(() => migrateToCurrent({ schemaVersion: '1' })).toThrow(
      /missing a numeric schemaVersion/,
    )
  })

  it('throws if schemaVersion is newer than CURRENT_SCHEMA_VERSION', () => {
    expect(() => migrateToCurrent({ schemaVersion: 2 })).toThrow(/is newer than current version/)
  })

  it('throws if schemaVersion is lower and no migration path exists', () => {
    expect(() => migrateToCurrent({ schemaVersion: 0 })).toThrow(
      /No migration defined from schemaVersion 0/,
    )
  })
})
