/**
 * Schema Change Policy:
 * - Adding an optional field or a new section type later is additive and keeps `schemaVersion: 1`.
 * - Anything else is breaking: it needs a new `schemaVersion` and a migration (see `migrate.ts`).
 */

import * as z from 'zod'
import { Event } from './event.js'
import { MAX_SECTIONS, TEXT_MEDIUM, TEXT_SHORT } from './limits.js'
import { ImageRef, Locale, localized } from './primitives.js'
import { Section } from './sections/index.js'
import { Cover, Music, Theme } from './theme.js'

export const EventKind = z.enum([
  'wedding',
  'fotiha',
  'beshik_tuy',
  'sunnat_tuy',
  'muchal',
  'yubiley',
  'birthday',
  'custom',
])
export type EventKind = z.infer<typeof EventKind>

export const SeoConfig = z.strictObject({
  ogTitle: localized(TEXT_SHORT).optional(),
  ogDescription: localized(TEXT_MEDIUM).optional(),
  ogImage: ImageRef.optional(),
})
export type SeoConfig = z.infer<typeof SeoConfig>

export const invitationDocumentSchema = z.strictObject({
  schemaVersion: z.literal(1),
  kind: EventKind,
  locales: z.array(Locale).min(1).max(4),
  defaultLocale: Locale,
  event: Event,
  theme: Theme,
  cover: Cover,
  music: Music.optional(),
  sections: z.array(Section).max(MAX_SECTIONS),
  seo: SeoConfig.optional(),
})

export type InvitationDocument = z.infer<typeof invitationDocumentSchema>
