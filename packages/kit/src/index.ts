export { default as KitHello } from './components/KitHello.vue'
export { clamp } from './utils/clamp.js'

export const KIT_VERSION = '0.0.0'

export * from './schema/index.js'
export * from './document/walk.js'
export * from './document/bindings.js'
export * from './document/validate.js'
export * from './document/audience.js'
export * from './document/migrate.js'

export * from './text/apostrophe.js'
export * from './text/translit.js'
export * from './text/localize.js'
export * from './datetime/tables.js'
export * from './datetime/tashkent.js'
export * from './datetime/format.js'
export * from './datetime/countdown.js'
export * from './bindings/resolve.js'
export * from './links/maps.js'
export {
  buildIcs,
  type BuildIcsInput,
  type CalendarContext,
  DEFAULT_PART_DURATION_MIN,
  googleCalendarUrl,
} from './links/calendar.js'
export * from './calendar/ics.js'

export * from './theme/contrast.js'
export * from './theme/tokens.js'
export * from './theme/presets.js'
export * from './theme/fonts.js'
export * from './theme/ornaments.js'
export * from './theme/known.js'

export * from './registry/index.js'
export * from './render/types.js'
export * from './render/services.js'
export * from './render/context.js'
export * from './render/ui-strings.js'
export * from './render/icons.js'
export { default as TkIcon } from './render/TkIcon.vue'
export { default as InvitationRenderer } from './render/InvitationRenderer.vue'
export { default as SectionShell } from './render/SectionShell.vue'
export { default as CoverGate } from './render/cover/CoverGate.vue'
export { default as CoverPreviewStrip } from './render/cover/CoverPreviewStrip.vue'
export { default as MusicToggle } from './render/music/MusicToggle.vue'
export { useInvitationAudio } from './render/music/useInvitationAudio.js'
export * from './samples/index.js'
