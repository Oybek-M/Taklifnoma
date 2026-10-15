import * as z from 'zod'
import { TEXT_SHORT } from './limits.js'

export const Locale = z.enum(['uz-Latn', 'uz-Cyrl', 'ru', 'en'])
export type Locale = z.infer<typeof Locale>

export const localized = (max: number) =>
  z.strictObject({
    'uz-Latn': z.string().max(max).optional(),
    'uz-Cyrl': z.string().max(max).optional(),
    'ru': z.string().max(max).optional(),
    'en': z.string().max(max).optional(),
  })

export const LocalizedText = localized(TEXT_SHORT)
export type LocalizedText = z.infer<ReturnType<typeof localized>>

export const LocalId = z.string().regex(/^[a-z][a-z0-9-]{0,23}$/)
export type LocalId = z.infer<typeof LocalId>

export const Uuid = z.uuid()
export type Uuid = z.infer<typeof Uuid>

export const HexColor = z.string().regex(/^#[0-9a-fA-F]{6}$/)
export type HexColor = z.infer<typeof HexColor>

export const HttpsUrl = z.string().regex(/^https:\/\/\S+$/).max(2000)
export type HttpsUrl = z.infer<typeof HttpsUrl>

export const Phone = z.string().regex(/^\+[1-9][0-9]{6,14}$/)
export type Phone = z.infer<typeof Phone>

export const TelegramUsername = z.string().regex(/^[A-Za-z0-9_]{5,32}$/)
export type TelegramUsername = z.infer<typeof TelegramUsername>

export const ImageRef = z.strictObject({
  assetId: Uuid,
  focal: z.tuple([z.number().min(0).max(1), z.number().min(0).max(1)]).optional(),
  alt: localized(TEXT_SHORT).optional(),
})
export type ImageRef = z.infer<typeof ImageRef>
