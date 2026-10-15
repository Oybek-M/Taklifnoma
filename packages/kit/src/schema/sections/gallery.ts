import * as z from 'zod'
import { MAX_GALLERY_IMAGES, TEXT_SHORT } from '../limits.js'
import { ImageRef, localized } from '../primitives.js'
import { createSectionSchema } from './common.js'

export const GallerySectionVariants = ['grid', 'slider'] as const

export const GallerySectionProps = z.strictObject({
  title: localized(TEXT_SHORT).optional(),
  images: z.array(ImageRef).min(1).max(MAX_GALLERY_IMAGES),
  lightbox: z.boolean(),
})
export type GallerySectionProps = z.infer<typeof GallerySectionProps>

export const GallerySection = createSectionSchema(
  'gallery',
  GallerySectionVariants,
  GallerySectionProps,
)
export type GallerySection = z.infer<typeof GallerySection>
