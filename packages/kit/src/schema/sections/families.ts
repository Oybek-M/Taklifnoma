import * as z from 'zod'
import { TEXT_SHORT } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const FamiliesSectionVariants = ['columns', 'stacked'] as const

export const FamiliesSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  showMembers: z.boolean(),
})
export type FamiliesSectionProps = z.infer<typeof FamiliesSectionProps>

export const FamiliesSection = createSectionSchema(
  'families',
  FamiliesSectionVariants,
  FamiliesSectionProps,
)
export type FamiliesSection = z.infer<typeof FamiliesSection>
