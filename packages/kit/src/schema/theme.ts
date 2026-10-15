import * as z from 'zod'
import { TEXT_SHORT } from './limits.js'
import { HexColor, LocalId, localized, Uuid } from './primitives.js'

export const Theme = z.strictObject({
  preset: LocalId,
  colors: z.strictObject({
    bg: HexColor,
    surface: HexColor,
    text: HexColor,
    muted: HexColor,
    primary: HexColor,
    onPrimary: HexColor,
  }),
  fonts: z.strictObject({
    display: LocalId,
    body: LocalId,
    script: LocalId.optional(),
  }),
  scale: z.strictObject({
    type: z.enum(['sm', 'md', 'lg']),
    space: z.enum(['sm', 'md', 'lg']),
    radius: z.enum(['none', 'sm', 'md', 'lg']),
  }),
  motion: z.enum(['off', 'gentle', 'lively']),
  ornament: LocalId.optional(),
})
export type Theme = z.infer<typeof Theme>

export const Cover = z.strictObject({
  style: z.enum(['envelope', 'curtain', 'simple']),
  buttonText: localized(TEXT_SHORT).optional(),
  showGuestName: z.boolean(),
})
export type Cover = z.infer<typeof Cover>

export const LibraryMusic = z.strictObject({
  source: z.literal('library'),
  trackId: Uuid,
  startAt: z.number().min(0).max(600),
  volume: z.number().min(0).max(1),
  loop: z.boolean(),
})

export const UploadMusic = z.strictObject({
  source: z.literal('upload'),
  assetId: Uuid,
  startAt: z.number().min(0).max(600),
  volume: z.number().min(0).max(1),
  loop: z.boolean(),
})

export const Music = z.discriminatedUnion('source', [LibraryMusic, UploadMusic])
export type Music = z.infer<typeof Music>
