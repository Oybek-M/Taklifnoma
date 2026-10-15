import {
  type InvitationDocument,
  invitationDocumentSchema,
  type Locale,
  type LocalizedText,
  MAX_DOC_BYTES,
  SECTION_LIMITS,
} from '../schema/index.js'
import { validateBindings } from './bindings.js'
import { forEachLocalizedText } from './walk.js'

export const ISSUE_CODES = [
  'DOC_TOO_LARGE',
  'DOC_SCHEMA',
  'DOC_LOCALE_DUPLICATE',
  'DOC_DEFAULT_LOCALE_MISSING',
  'DOC_ID_DUPLICATE',
  'DOC_PART_REF_UNKNOWN',
  'DOC_PART_TIME_ORDER',
  'DOC_TEXT_REQUIRED_EMPTY',
  'DOC_TEXT_LOCALE_DISABLED',
  'DOC_BINDING_INVALID',
  'DOC_CONTACT_EMPTY',
  'DOC_SECTION_LIMIT',
  'DOC_RSVP_DISABLED',
  'DOC_FONT_UNKNOWN',
  'DOC_PRESET_UNKNOWN',
  'DOC_ORNAMENT_UNKNOWN',
] as const

export type IssueCode = (typeof ISSUE_CODES)[number]
export type IssueSeverity = 'error' | 'warning'

export interface Issue {
  code: IssueCode
  severity: IssueSeverity
  path: (string | number)[]
  message: string
}

export interface ValidateContext {
  knownFonts?: ReadonlySet<string>
  knownPresets?: ReadonlySet<string>
  knownOrnaments?: ReadonlySet<string>
}

export type ValidateResult
  = | { ok: true, doc: InvitationDocument, issues: Issue[] }
    | { ok: false, issues: Issue[] }

export function validateDocument(input: unknown, ctx?: ValidateContext): ValidateResult {
  // 1. Check serialized size
  let serialized: string
  try {
    serialized = JSON.stringify(input)
  }
  catch {
    serialized = ''
  }

  if (serialized && new TextEncoder().encode(serialized).length > MAX_DOC_BYTES) {
    return {
      ok: false,
      issues: [
        {
          code: 'DOC_TOO_LARGE',
          severity: 'error',
          path: [],
          message: `Document size exceeds maximum of ${MAX_DOC_BYTES} bytes`,
        },
      ],
    }
  }

  // 2. Parse with Zod
  const parsed = invitationDocumentSchema.safeParse(input)
  if (!parsed.success) {
    const schemaIssues: Issue[] = parsed.error.issues.map(zIssue => ({
      code: 'DOC_SCHEMA',
      severity: 'error',
      path: zIssue.path as (string | number)[],
      message: zIssue.message,
    }))
    return { ok: false, issues: schemaIssues }
  }

  const doc = parsed.data
  const issues: Issue[] = []

  // 3. Semantic rules
  // 3.1 DOC_LOCALE_DUPLICATE
  const seenLocales = new Set<string>()
  let hasLocaleDup = false
  for (const loc of doc.locales) {
    if (seenLocales.has(loc)) {
      hasLocaleDup = true
      break
    }
    seenLocales.add(loc)
  }
  if (hasLocaleDup) {
    issues.push({
      code: 'DOC_LOCALE_DUPLICATE',
      severity: 'error',
      path: ['locales'],
      message: 'Duplicate locale found in locales list',
    })
  }

  // 3.2 DOC_DEFAULT_LOCALE_MISSING
  if (!doc.locales.includes(doc.defaultLocale)) {
    issues.push({
      code: 'DOC_DEFAULT_LOCALE_MISSING',
      severity: 'error',
      path: ['defaultLocale'],
      message: `Default locale "${doc.defaultLocale}" is not in locales list`,
    })
  }

  // 3.3 DOC_ID_DUPLICATE (parts)
  const seenPartIds = new Set<string>()
  for (const [i, part] of doc.event.parts.entries()) {
    if (seenPartIds.has(part.id)) {
      issues.push({
        code: 'DOC_ID_DUPLICATE',
        severity: 'error',
        path: ['event', 'parts', i, 'id'],
        message: `Duplicate part id "${part.id}"`,
      })
    }
    seenPartIds.add(part.id)
  }

  // 3.4 DOC_ID_DUPLICATE (sections)
  const seenSectionIds = new Set<string>()
  for (const [i, sec] of doc.sections.entries()) {
    if (seenSectionIds.has(sec.id)) {
      issues.push({
        code: 'DOC_ID_DUPLICATE',
        severity: 'error',
        path: ['sections', i, 'id'],
        message: `Duplicate section id "${sec.id}"`,
      })
    }
    seenSectionIds.add(sec.id)
  }

  // Valid part IDs set for checking references
  const validPartIds = new Set(doc.event.parts.map(p => p.id))

  // 3.5 DOC_PART_REF_UNKNOWN (sections partId / partIds)
  for (const [i, sec] of doc.sections.entries()) {
    const props = sec.props as Record<string, unknown>
    if ('partId' in props && typeof props.partId === 'string') {
      if (!validPartIds.has(props.partId)) {
        issues.push({
          code: 'DOC_PART_REF_UNKNOWN',
          severity: 'error',
          path: ['sections', i, 'props', 'partId'],
          message: `Section "${sec.id}" references unknown partId "${props.partId}"`,
        })
      }
    }
    if ('partIds' in props && Array.isArray(props.partIds)) {
      for (const [j, pid] of props.partIds.entries()) {
        if (typeof pid === 'string' && !validPartIds.has(pid)) {
          issues.push({
            code: 'DOC_PART_REF_UNKNOWN',
            severity: 'error',
            path: ['sections', i, 'props', 'partIds', j],
            message: `Section "${sec.id}" references unknown partId "${pid}"`,
          })
        }
      }
    }
  }

  // 3.6 DOC_PART_TIME_ORDER
  for (const [i, part] of doc.event.parts.entries()) {
    if (part.end !== undefined) {
      const startTime = new Date(part.start).getTime()
      const endTime = new Date(part.end).getTime()
      if (endTime <= startTime) {
        issues.push({
          code: 'DOC_PART_TIME_ORDER',
          severity: 'error',
          path: ['event', 'parts', i, 'end'],
          message: `Part "${part.id}" end time must be after start time`,
        })
      }
    }
  }

  // 3.7 DOC_TEXT_REQUIRED_EMPTY
  const checkRequiredText = (
    textObj: LocalizedText | undefined,
    path: (string | number)[],
  ) => {
    const val = textObj ? textObj[doc.defaultLocale] : undefined
    if (val === undefined || val.trim() === '') {
      issues.push({
        code: 'DOC_TEXT_REQUIRED_EMPTY',
        severity: 'error',
        path: [...path, doc.defaultLocale],
        message: `Required text at ${path.join('.')} has empty value for default locale "${doc.defaultLocale}"`,
      })
    }
  }

  checkRequiredText(doc.event.title, ['event', 'title'])
  for (const [i, person] of doc.event.people.entries()) {
    checkRequiredText(person.name, ['event', 'people', i, 'name'])
  }
  if (doc.event.hosts) {
    for (const [i, host] of doc.event.hosts.entries()) {
      checkRequiredText(host.label, ['event', 'hosts', i, 'label'])
    }
  }
  for (const [i, part] of doc.event.parts.entries()) {
    checkRequiredText(part.label, ['event', 'parts', i, 'label'])
    checkRequiredText(part.venue.name, ['event', 'parts', i, 'venue', 'name'])
    checkRequiredText(part.venue.address, ['event', 'parts', i, 'venue', 'address'])
  }
  if (doc.event.contacts) {
    for (const [i, contact] of doc.event.contacts.entries()) {
      checkRequiredText(contact.label, ['event', 'contacts', i, 'label'])
    }
  }
  for (const [i, sec] of doc.sections.entries()) {
    if (sec.type === 'invitation-text') {
      const props = sec.props as { body: LocalizedText }
      checkRequiredText(props.body, ['sections', i, 'props', 'body'])
    }
  }

  // 3.8 & 3.9 & 3.5(for bindings): Localized texts check (walker)
  const docLocalesSet = new Set<string>(doc.locales)
  forEachLocalizedText(doc, (path, textObj) => {
    for (const loc of Object.keys(textObj)) {
      if (!docLocalesSet.has(loc)) {
        issues.push({
          code: 'DOC_TEXT_LOCALE_DISABLED',
          severity: 'warning',
          path: [...path, loc],
          message: `Locale "${loc}" is disabled in document`,
        })
      }

      const text = textObj[loc as Locale]
      if (typeof text === 'string') {
        const bindingIssues = validateBindings(text, validPartIds)
        for (const bi of bindingIssues) {
          issues.push({
            code: bi.code,
            severity: 'error',
            path: [...path, loc],
            message: `${bi.code}: ${bi.raw}`,
          })
        }
      }
    }
  })

  // 3.10 DOC_CONTACT_EMPTY
  if (doc.event.contacts) {
    for (const [i, contact] of doc.event.contacts.entries()) {
      if (!contact.phone && !contact.telegram) {
        issues.push({
          code: 'DOC_CONTACT_EMPTY',
          severity: 'error',
          path: ['event', 'contacts', i],
          message: `Contact at index ${i} has neither phone nor telegram`,
        })
      }
    }
  }

  // 3.11 DOC_SECTION_LIMIT
  const sectionCounts: Partial<Record<string, number>> = {}
  for (const sec of doc.sections) {
    sectionCounts[sec.type] = (sectionCounts[sec.type] || 0) + 1
  }
  for (const [type, count] of Object.entries(sectionCounts)) {
    const limit = SECTION_LIMITS[type as keyof typeof SECTION_LIMITS]
    if (limit !== undefined && count !== undefined && count > limit) {
      issues.push({
        code: 'DOC_SECTION_LIMIT',
        severity: 'error',
        path: ['sections'],
        message: `Section type "${type}" count (${count}) exceeds limit of ${limit}`,
      })
    }
  }

  // 3.12 DOC_RSVP_DISABLED
  if (!doc.event.rsvp.enabled) {
    for (const [i, sec] of doc.sections.entries()) {
      if (sec.type === 'rsvp') {
        issues.push({
          code: 'DOC_RSVP_DISABLED',
          severity: 'warning',
          path: ['sections', i],
          message: 'RSVP section present while RSVP is disabled in event settings',
        })
      }
    }
  }

  // 3.13 Context checks: DOC_PRESET_UNKNOWN, DOC_FONT_UNKNOWN, DOC_ORNAMENT_UNKNOWN
  if (ctx?.knownPresets) {
    if (!ctx.knownPresets.has(doc.theme.preset)) {
      issues.push({
        code: 'DOC_PRESET_UNKNOWN',
        severity: 'error',
        path: ['theme', 'preset'],
        message: `Unknown theme preset "${doc.theme.preset}"`,
      })
    }
  }

  if (ctx?.knownFonts) {
    if (!ctx.knownFonts.has(doc.theme.fonts.display)) {
      issues.push({
        code: 'DOC_FONT_UNKNOWN',
        severity: 'error',
        path: ['theme', 'fonts', 'display'],
        message: `Unknown display font "${doc.theme.fonts.display}"`,
      })
    }
    if (!ctx.knownFonts.has(doc.theme.fonts.body)) {
      issues.push({
        code: 'DOC_FONT_UNKNOWN',
        severity: 'error',
        path: ['theme', 'fonts', 'body'],
        message: `Unknown body font "${doc.theme.fonts.body}"`,
      })
    }
    if (doc.theme.fonts.script && !ctx.knownFonts.has(doc.theme.fonts.script)) {
      issues.push({
        code: 'DOC_FONT_UNKNOWN',
        severity: 'error',
        path: ['theme', 'fonts', 'script'],
        message: `Unknown script font "${doc.theme.fonts.script}"`,
      })
    }
  }

  if (ctx?.knownOrnaments && doc.theme.ornament) {
    if (!ctx.knownOrnaments.has(doc.theme.ornament)) {
      issues.push({
        code: 'DOC_ORNAMENT_UNKNOWN',
        severity: 'error',
        path: ['theme', 'ornament'],
        message: `Unknown ornament "${doc.theme.ornament}"`,
      })
    }
  }

  const hasError = issues.some(i => i.severity === 'error')
  if (hasError) {
    return { ok: false, issues }
  }

  return { ok: true, doc, issues }
}
