import * as z from 'zod'
import { TEXT_SHORT } from '../limits.js'
import { LocalId, localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const CountdownSectionVariants = ['boxes', 'inline'] as const

export const CountdownSectionProps = z.strictObject({
  partId: LocalId.optional(),
  title: localized(TEXT_SHORT).optional(),
})
export type CountdownSectionProps = z.infer<typeof CountdownSectionProps>

export const CountdownSection = createSectionSchema(
  'countdown',
  CountdownSectionVariants,
  CountdownSectionProps,
)
export type CountdownSection = z.infer<typeof CountdownSection>
