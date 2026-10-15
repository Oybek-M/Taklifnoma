import * as z from 'zod'
import { TEXT_SHORT } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const WishesSectionVariants = ['wall', 'list'] as const

export const WishesSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  moderation: z.enum(['pre', 'post']),
  allowPrivate: z.boolean(),
})
export type WishesSectionProps = z.infer<typeof WishesSectionProps>

export const WishesSection = createSectionSchema(
  'wishes',
  WishesSectionVariants,
  WishesSectionProps,
)
export type WishesSection = z.infer<typeof WishesSection>
