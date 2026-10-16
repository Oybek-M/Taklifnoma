import type { InjectionKey, Ref } from 'vue'
import type { InvitationDocument, Locale, LocalizedText } from '../schema/index.js'
import type { UiStrings } from './ui-strings.js'

export interface InvitationServices {
  shareUrl?: string
}

export interface AudioState {
  isPlaying: Ref<boolean>
  isAvailable: Ref<boolean>
  play: () => Promise<void>
  pause: () => void
  toggle: () => void
}

export interface RendererContext {
  doc: InvitationDocument
  locale: Locale
  mode: 'public' | 'editor'
  guestName?: string
  selectedId?: string
  assetUrl: (assetId: string) => string
  calendarUrl?: (partId: string) => string
  services?: InvitationServices
  now?: number
  ui: UiStrings
  resolve: (text?: LocalizedText | string, partId?: string) => string
  emitSelect?: (sectionId: string) => void
  audio?: AudioState
}

export const RENDERER_CONTEXT_KEY: InjectionKey<RendererContext> = Symbol('RendererContext')
