import * as z from 'zod'
import { TEXT_SHORT } from '../limits.js'
import { localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const ShareChannel = z.enum(['telegram', 'whatsapp', 'copy', 'qr'])
export type ShareChannel = z.infer<typeof ShareChannel>

export const ShareSectionVariants = ['buttons'] as const

export const ShareSectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  channels: z.array(ShareChannel).min(1).max(4),
})
export type ShareSectionProps = z.infer<typeof ShareSectionProps>

export const ShareSection = createSectionSchema(
  'share',
  ShareSectionVariants,
  ShareSectionProps,
)
export type ShareSection = z.infer<typeof ShareSection>
