// Every future schema migration needs a golden test.

export const CURRENT_SCHEMA_VERSION = 1

type MigrationFn = (doc: unknown) => unknown
const migrations: Record<number, MigrationFn> = {}

export function migrateToCurrent(input: unknown): unknown {
  if (typeof input !== 'object' || input === null) {
    throw new Error('Invalid document: input must be an object')
  }

  const version = (input as Record<string, unknown>).schemaVersion
  if (typeof version !== 'number') {
    throw new Error('Document is missing a numeric schemaVersion')
  }

  if (version === CURRENT_SCHEMA_VERSION) {
    return input
  }

  if (version > CURRENT_SCHEMA_VERSION) {
    throw new Error(
      `Document schemaVersion ${version} is newer than current version ${CURRENT_SCHEMA_VERSION}`,
    )
  }

  let currentDoc: unknown = input
  for (let v = version; v < CURRENT_SCHEMA_VERSION; v++) {
    const migrate = migrations[v]
    if (!migrate) {
      throw new Error(`No migration defined from schemaVersion ${v} to ${v + 1}`)
    }
    currentDoc = migrate(currentDoc)
  }

  return currentDoc
}
