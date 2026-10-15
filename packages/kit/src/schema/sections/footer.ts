import * as z from 'zod'
import { TEXT_MEDIUM } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const FooterSectionVariants = ['simple'] as const

export const FooterSectionProps = z.strictObject({
  text: localized(TEXT_MEDIUM).optional(),
  showBranding: z.boolean(),
})
export type FooterSectionProps = z.infer<typeof FooterSectionProps>

export const FooterSection = createSectionSchema(
  'footer',
  FooterSectionVariants,
  FooterSectionProps,
)
export type FooterSection = z.infer<typeof FooterSection>
