import * as z from 'zod'
import { createSectionSchema } from './common.js'

export const BismillahSectionVariants = ['calligraphy', 'text'] as const

export const BismillahSectionProps = z.strictObject({
  showTranslation: z.boolean(),
})
export type BismillahSectionProps = z.infer<typeof BismillahSectionProps>

export const BismillahSection = createSectionSchema(
  'bismillah',
  BismillahSectionVariants,
  BismillahSectionProps,
)
export type BismillahSection = z.infer<typeof BismillahSection>
