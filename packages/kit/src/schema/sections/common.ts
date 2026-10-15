import * as z from 'zod'
import { HexColor, ImageRef, LocalId } from '../primitives.js'

export const TokenBackground = z.strictObject({
  kind: z.literal('token'),
  token: z.enum(['bg', 'surface', 'primary']),
})

export const ColorBackground = z.strictObject({
  kind: z.literal('color'),
  color: HexColor,
})

export const ImageBackground = z.strictObject({
  kind: z.literal('image'),
  image: ImageRef,
  overlay: z.number().min(0).max(0.9).optional(),
})

export const PatternBackground = z.strictObject({
  kind: z.literal('pattern'),
  pattern: LocalId,
})

export const Background = z.discriminatedUnion('kind', [
  TokenBackground,
  ColorBackground,
  ImageBackground,
  PatternBackground,
])
export type Background = z.infer<typeof Background>

export const SectionStyle = z.strictObject({
  bg: Background.optional(),
  pad: z.enum(['none', 'sm', 'md', 'lg', 'xl']).optional(),
  align: z.enum(['start', 'center', 'end']).optional(),
  anim: z.enum(['none', 'fade', 'fade-up', 'zoom']).optional(),
  divider: z.enum(['none', 'line', 'ornament']).optional(),
})
export type SectionStyle = z.infer<typeof SectionStyle>

export function createSectionSchema<
  TType extends string,
  TVariants extends readonly [string, ...string[]],
  TProps extends z.ZodTypeAny,
>(type: TType, variants: TVariants, propsSchema: TProps) {
  return z.strictObject({
    id: LocalId,
    type: z.literal(type),
    variant: z.enum(variants),
    visible: z.boolean(),
    props: propsSchema,
    style: SectionStyle.optional(),
  })
}
