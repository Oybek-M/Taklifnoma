import * as z from 'zod'
import { MAX_PARTS, TEXT_SHORT } from '../limits.js'
import { LocalId, localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const ProgramSectionVariants = ['timeline', 'cards'] as const

export const ProgramSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  partIds: z.array(LocalId).max(MAX_PARTS).optional(),
  showVenue: z.boolean(),
})
export type ProgramSectionProps = z.infer<typeof ProgramSectionProps>

export const ProgramSection = createSectionSchema(
  'program',
  ProgramSectionVariants,
  ProgramSectionProps,
)
export type ProgramSection = z.infer<typeof ProgramSection>
