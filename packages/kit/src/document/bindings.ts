export type BindingFormat = 'date' | 'time' | 'weekday' | 'datetime'

export interface ParsedBinding {
  raw: string
  index: number
  path: string
  format?: BindingFormat
}

export interface BindingIssue {
  code: 'DOC_BINDING_INVALID' | 'DOC_PART_REF_UNKNOWN'
  raw: string
}

const CANDIDATE_REGEX = /\{[^{}\n]{0,64}\}/g
const VALID_PERSON_ROLES = new Set(['groom', 'bride', 'celebrant', 'child', 'other'])
const VALID_HOST_SIDES = new Set(['groom', 'bride', 'host'])
const VALID_PART_PROPS = new Set(['label', 'start', 'end', 'venue', 'address'])
const VALID_FORMATS = new Set<BindingFormat>(['date', 'time', 'weekday', 'datetime'])
const LOCAL_ID_REGEX = /^[a-z][a-z0-9-]{0,23}$/

export function parseCandidate(candidate: string): { path: string, format?: BindingFormat } | null {
  if (!candidate.startsWith('{') || !candidate.endsWith('}')) {
    return null
  }
  const inner = candidate.slice(1, -1)
  if (inner.length === 0) {
    return null
  }

  const parts = inner.split('|')
  if (parts.length > 2) {
    return null
  }

  const path = parts[0]
  if (path === undefined) {
    return null
  }
  const format = parts.length === 2 ? parts[1] : undefined

  if (format !== undefined) {
    if (!VALID_FORMATS.has(format as BindingFormat)) {
      return null
    }
    const isDatePath = path === 'date'
    const isPartTimePath = /^part\.[a-z][a-z0-9-]{0,23}\.(start|end)$/.test(path)
    if (!isDatePath && !isPartTimePath) {
      return null
    }
  }

  if (path === 'guest' || path === 'date' || path === 'event.title') {
    return { path, format: format as BindingFormat | undefined }
  }

  if (path.startsWith('people.')) {
    const role = path.slice('people.'.length)
    if (!VALID_PERSON_ROLES.has(role)) {
      return null
    }
    return { path, format: format as BindingFormat | undefined }
  }

  if (path.startsWith('hosts.')) {
    const side = path.slice('hosts.'.length)
    if (!VALID_HOST_SIDES.has(side)) {
      return null
    }
    return { path, format: format as BindingFormat | undefined }
  }

  if (path.startsWith('part.')) {
    const segments = path.slice('part.'.length).split('.')
    if (segments.length !== 2) {
      return null
    }
    const [partId, prop] = segments
    if (!partId || !prop || !LOCAL_ID_REGEX.test(partId)) {
      return null
    }
    if (!VALID_PART_PROPS.has(prop)) {
      return null
    }
    return { path, format: format as BindingFormat | undefined }
  }

  return null
}

function findUnbalancedBraces(text: string): { index: number, char: string }[] {
  const matches = [...text.matchAll(CANDIDATE_REGEX)]
  const inCandidate = new Uint8Array(text.length)

  for (const m of matches) {
    const start = m.index!
    const end = start + m[0].length
    for (let i = start; i < end; i++) {
      inCandidate[i] = 1
    }
  }

  const unbalanced: { index: number, char: string }[] = []
  for (let i = 0; i < text.length; i++) {
    const ch = text[i]
    if (ch && (ch === '{' || ch === '}') && inCandidate[i] === 0) {
      unbalanced.push({ index: i, char: ch })
    }
  }
  return unbalanced
}

export function parseBindings(text: string): ParsedBinding[] {
  const unbalanced = findUnbalancedBraces(text)
  const firstUnbalanced = unbalanced[0]
  if (firstUnbalanced) {
    throw new Error(`Unbalanced brace '${firstUnbalanced.char}' at position ${firstUnbalanced.index}`)
  }

  const results: ParsedBinding[] = []
  const matches = [...text.matchAll(CANDIDATE_REGEX)]

  for (const m of matches) {
    const raw = m[0]
    const index = m.index!
    const parsed = parseCandidate(raw)
    if (!parsed) {
      throw new Error(`Invalid binding '${raw}' at position ${index}`)
    }
    results.push({
      raw,
      index,
      path: parsed.path,
      ...(parsed.format ? { format: parsed.format } : {}),
    })
  }

  return results
}

export function validateBindings(
  text: string,
  partIds: ReadonlySet<string>,
): BindingIssue[] {
  const issues: BindingIssue[] = []
  const unbalanced = findUnbalancedBraces(text)

  for (const u of unbalanced) {
    // Collect the unclosed substring or brace as raw
    const raw = text.slice(u.index, Math.min(text.length, u.index + 65))
    issues.push({ code: 'DOC_BINDING_INVALID', raw })
  }

  const matches = [...text.matchAll(CANDIDATE_REGEX)]
  for (const m of matches) {
    const raw = m[0]
    const parsed = parseCandidate(raw)
    if (!parsed) {
      issues.push({ code: 'DOC_BINDING_INVALID', raw })
      continue
    }

    if (parsed.path.startsWith('part.')) {
      const segments = parsed.path.split('.')
      const partId = segments[1]
      if (partId && !partIds.has(partId)) {
        issues.push({ code: 'DOC_PART_REF_UNKNOWN', raw })
      }
    }
  }

  return issues
}
