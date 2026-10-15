import * as z from 'zod'
import { TEXT_LONG, TEXT_SHORT } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const InvitationTextSectionVariants = ['classic', 'modern'] as const

export const InvitationTextSectionProps = z.strictObject({
  greeting: localized(TEXT_SHORT).optional(),
  body: localized(TEXT_LONG),
  signature: localized(TEXT_SHORT).optional(),
})
export type InvitationTextSectionProps = z.infer<typeof InvitationTextSectionProps>

export const InvitationTextSection = createSectionSchema(
  'invitation-text',
  InvitationTextSectionVariants,
  InvitationTextSectionProps,
)
export type InvitationTextSection = z.infer<typeof InvitationTextSection>
