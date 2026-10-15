import * as z from 'zod'
import { MAX_PARTS, TEXT_SHORT } from '../limits.js'
import { LocalId, localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const VenueSectionVariants = ['card', 'split', 'minimal'] as const

export const VenueSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  partIds: z.array(LocalId).max(MAX_PARTS).optional(),
  showMapButtons: z.boolean(),
  showCalendarButton: z.boolean(),
})
export type VenueSectionProps = z.infer<typeof VenueSectionProps>

export const VenueSection = createSectionSchema(
  'venue',
  VenueSectionVariants,
  VenueSectionProps,
)
export type VenueSection = z.infer<typeof VenueSection>
