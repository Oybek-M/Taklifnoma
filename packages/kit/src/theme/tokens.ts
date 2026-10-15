import type { Theme } from '../schema/index.js'
import { FONT_REGISTRY } from './fonts.js'

const TEXT_BASE_REM = { sm: 0.9375, md: 1, lg: 1.0625 } as const
const TEXT_RATIO = 1.2
const SPACE_REM = { sm: 0.75, md: 1, lg: 1.375 } as const
const RADIUS = { none: '0', sm: '6px', md: '12px', lg: '20px' } as const
const MOTION_DURATION = { off: '0ms', gentle: '600ms', lively: '400ms' } as const
const MOTION_DISTANCE = { off: '0px', gentle: '12px', lively: '24px' } as const

/** Number of steps in the type scale (`--tk-text-1` … `--tk-text-5`). */
const TEXT_STEPS = 5

function rem(value: number): string {
  return `${value.toFixed(3)}rem`
}

function fontStack(fontId: string): string {
  const entry = FONT_REGISTRY.find(font => font.id === fontId)
  if (!entry) {
    return 'serif'
  }
  return `'${entry.family}', ${entry.fallback}`
}

/**
 * Converts a theme into the CSS custom properties used by the renderer.
 * Step n of the type scale is `base * ratio^(n - 1)`.
 */
export function themeToCssVars(theme: Theme): Record<string, string> {
  const base = TEXT_BASE_REM[theme.scale.type]
  const display = fontStack(theme.fonts.display)

  const vars: Record<string, string> = {
    '--tk-color-bg': theme.colors.bg,
    '--tk-color-surface': theme.colors.surface,
    '--tk-color-text': theme.colors.text,
    '--tk-color-muted': theme.colors.muted,
    '--tk-color-primary': theme.colors.primary,
    '--tk-color-on-primary': theme.colors.onPrimary,
    '--tk-font-display': display,
    '--tk-font-body': fontStack(theme.fonts.body),
    '--tk-font-script': theme.fonts.script ? fontStack(theme.fonts.script) : display,
    '--tk-text-base': `${base}rem`,
    '--tk-text-ratio': String(TEXT_RATIO),
    '--tk-space': `${SPACE_REM[theme.scale.space]}rem`,
    '--tk-radius': RADIUS[theme.scale.radius],
    '--tk-motion-duration': MOTION_DURATION[theme.motion],
    '--tk-motion-distance': MOTION_DISTANCE[theme.motion],
  }

  for (let step = 1; step <= TEXT_STEPS; step++) {
    vars[`--tk-text-${step}`] = rem(base * TEXT_RATIO ** (step - 1))
  }

  return vars
}

/** Serializes CSS variables as `--a: b; --c: d` with the keys sorted. */
export function cssVarsToStyle(vars: Record<string, string>): string {
  return Object.keys(vars)
    .sort()
    .map(key => `${key}: ${vars[key]}`)
    .join('; ')
}
