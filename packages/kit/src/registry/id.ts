import type { InvitationDocument } from '../schema/index.js'

/**
 * Returns the first available section id in the sequence `s1`, `s2`, `s3`, ...
 */
export function createSectionId(doc: InvitationDocument): string {
  const existing = new Set(doc.sections.map(s => s.id))
  let counter = 1
  while (existing.has(`s${counter}`)) {
    counter++
  }
  return `s${counter}`
}
