import * as z from 'zod'
import { TEXT_MEDIUM, TEXT_SHORT } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const RsvpSectionVariants = ['form'] as const

export const RsvpSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  note: localized(TEXT_MEDIUM).optional(),
})
export type RsvpSectionProps = z.infer<typeof RsvpSectionProps>

export const RsvpSection = createSectionSchema('rsvp', RsvpSectionVariants, RsvpSectionProps)
export type RsvpSection = z.infer<typeof RsvpSection>
