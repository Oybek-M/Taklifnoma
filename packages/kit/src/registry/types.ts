import type { Component } from 'vue'
import type { InvitationDocument, LocalizedText, Section, SectionType } from '../schema/index.js'

export type FieldType
  = | 'text'
    | 'textarea'
    | 'localized-text'
    | 'localized-textarea'
    | 'switch'
    | 'select'
    | 'multiselect'
    | 'number'
    | 'part-picker'
    | 'part-multiselect'
    | 'image'
    | 'image-list'

export interface FieldOption {
  value: string
  label: LocalizedText
}

export interface FieldDef {
  key: string
  type: FieldType
  label: LocalizedText
  help?: LocalizedText
  options?: FieldOption[]
  min?: number
  max?: number
  bindingsHint?: boolean
}

export type StyleOption = 'bg' | 'pad' | 'align' | 'anim' | 'divider'

export interface SectionDefinition<T extends SectionType = SectionType> {
  type: T
  label: LocalizedText
  icon: string
  category: 'intro' | 'event' | 'interactive' | 'closing'
  limit: number
  variants: readonly string[]
  fields: FieldDef[]
  styleOptions: StyleOption[]
  createDefault: (doc: InvitationDocument) => Extract<Section, { type: T }>
  component: () => Promise<Component>
}

export function defineSection<T extends SectionType>(def: SectionDefinition<T>): SectionDefinition<T> {
  return def
}
