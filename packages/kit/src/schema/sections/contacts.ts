import * as z from 'zod'
import { TEXT_SHORT } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const ContactsSectionVariants = ['buttons', 'list'] as const

export const ContactsSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
})
export type ContactsSectionProps = z.infer<typeof ContactsSectionProps>

export const ContactsSection = createSectionSchema(
  'contacts',
  ContactsSectionVariants,
  ContactsSectionProps,
)
export type ContactsSection = z.infer<typeof ContactsSection>
