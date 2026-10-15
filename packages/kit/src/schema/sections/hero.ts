import * as z from 'zod'
import { TEXT_SHORT } from '../limits.js'
import { ImageRef, LocalId, localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const HeroSectionVariants = ['photo-arch', 'photo-full', 'text-only'] as const

export const HeroSectionProps = z.strictObject({
  photo: ImageRef.optional(),
  title: localized(TEXT_SHORT).optional(),
  subtitle: localized(TEXT_SHORT).optional(),
  partId: LocalId.optional(),
  showDate: z.boolean(),
})
export type HeroSectionProps = z.infer<typeof HeroSectionProps>

export const HeroSection = createSectionSchema('hero', HeroSectionVariants, HeroSectionProps)
export type HeroSection = z.infer<typeof HeroSection>
