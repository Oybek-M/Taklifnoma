import type { InvitationDocument, Section } from '../schema/index.js'

export class AudienceEmptyError extends Error {
  constructor(message = 'No parts remain visible for audience') {
    super(message)
    this.name = 'AudienceEmptyError'
  }
}

export function filterForAudience(
  doc: InvitationDocument,
  visiblePartIds: readonly string[],
): InvitationDocument {
  const cloned: InvitationDocument = structuredClone(doc)
  const visibleSet = new Set(visiblePartIds)

  const remainingParts = cloned.event.parts.filter(p => visibleSet.has(p.id))
  if (remainingParts.length === 0) {
    throw new AudienceEmptyError('No parts remain visible for audience')
  }

  cloned.event.parts = remainingParts
  const remainingPartIds = new Set(remainingParts.map(p => p.id))

  const newSections: Section[] = []
  for (const sec of cloned.sections) {
    const props = sec.props as Record<string, unknown>
    let keep = true

    if ('partId' in props && props.partId !== undefined) {
      if (!remainingPartIds.has(props.partId as string)) {
        delete props.partId
      }
    }

    if ('partIds' in props && Array.isArray(props.partIds)) {
      if (props.partIds.length > 0) {
        const filtered = props.partIds.filter((pid: string) => remainingPartIds.has(pid))
        if (filtered.length === 0) {
          keep = false
        }
        else {
          props.partIds = filtered
        }
      }
    }

    if (keep) {
      newSections.push(sec)
    }
  }

  cloned.sections = newSections
  return cloned
}
