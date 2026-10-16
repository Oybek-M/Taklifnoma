<script setup lang="ts">
import type { InvitationDocument, Locale, LocalizedText } from '../schema/index.js'
import {
  computed,
  defineAsyncComponent,
  onMounted,
  provide,
  ref,
} from 'vue'
import { resolveText } from '../bindings/resolve.js'
import { SECTION_REGISTRY } from '../registry/sections.js'
import { cssVarsToStyle, themeToCssVars } from '../theme/tokens.js'
import CoverGate from './cover/CoverGate.vue'
import CoverPreviewStrip from './cover/CoverPreviewStrip.vue'
import MusicToggle from './music/MusicToggle.vue'
import { useInvitationAudio } from './music/useInvitationAudio.js'
import { getUiStrings } from './ui-strings.js'
import {
  type InvitationServices,
  RENDERER_CONTEXT_KEY,
  type RendererContext,
} from './types.js'

const props = withDefaults(defineProps<{
  doc: InvitationDocument
  locale: Locale
  mode?: 'public' | 'editor'
  slug?: string
  guestName?: string
  selectedId?: string
  assetUrl?: (assetId: string) => string
  musicSrc?: string
  calendarUrl?: (partId: string) => string
  services?: InvitationServices
  now?: number
}>(), {
  mode: 'public',
  assetUrl: (assetId: string) => assetId,
})

const emit = defineEmits<{
  select: [sectionId: string]
}>()

const isMounted = ref(false)

onMounted(() => {
  isMounted.value = true
})

// Audio composable
const { audioRef, audioState } = useInvitationAudio(props.musicSrc)

// Dynamic component loader map from the section registry
const componentMap: Record<string, ReturnType<typeof defineAsyncComponent>> = {}
for (const [type, def] of Object.entries(SECTION_REGISTRY)) {
  componentMap[type] = defineAsyncComponent(def.component)
}

function resolve(text?: LocalizedText | string, _partId?: string): string {
  if (!text) {
    return ''
  }
  const locText: LocalizedText = typeof text === 'string'
    ? {
        'uz-Latn': text,
        'uz-Cyrl': text,
        'ru': text,
        'en': text,
      }
    : text
  return resolveText(locText, {
    doc: props.doc,
    locale: props.locale,
    guestName: props.guestName,
  })
}

const ui = computed(() => getUiStrings(props.locale))

// Provide renderer context to all children
const contextValue: RendererContext = {
  doc: props.doc,
  locale: props.locale,
  mode: props.mode,
  slug: props.slug,
  guestName: props.guestName,
  selectedId: props.selectedId,
  assetUrl: props.assetUrl,
  calendarUrl: props.calendarUrl,
  services: props.services,
  now: props.now,
  ui: ui.value,
  resolve,
  emitSelect: (id: string) => emit('select', id),
  audio: audioState,
}

provide(RENDERER_CONTEXT_KEY, contextValue)

const rootStyle = computed(() => {
  const vars = themeToCssVars(props.doc.theme)
  return cssVarsToStyle(vars)
})

const visibleSections = computed(() => {
  if (props.mode === 'public') {
    return props.doc.sections.filter(s => s.visible !== false)
  }
  return props.doc.sections
})

function handleRootClick(e: MouseEvent) {
  if (props.mode === 'editor') {
    const target = e.target as HTMLElement | null
    if (target?.closest('a')) {
      e.preventDefault()
    }
  }
}
</script>

<template>
  <div
    class="tk-root"
    :lang="locale"
    :style="rootStyle"
    :class="{
      'tk-js': isMounted,
      'tk-editor-mode': mode === 'editor',
    }"
    @click="handleRootClick"
  >
    <!-- Hidden HTML audio element when musicSrc is provided -->
    <audio
      v-if="musicSrc"
      ref="audioRef"
      :src="musicSrc"
      preload="none"
      loop
    />

    <!-- Cover gate overlay in public mode -->
    <CoverGate v-if="mode === 'public'" />

    <!-- Static cover preview strip in editor mode -->
    <CoverPreviewStrip v-if="mode === 'editor'" />

    <!-- Render all document sections -->
    <main class="tk-sections-container">
      <component
        :is="componentMap[section.type]"
        v-for="section in visibleSections"
        :key="section.id"
        :section="section"
        :selected="mode === 'editor' && selectedId === section.id"
        @select="emit('select', $event)"
      />
    </main>

    <!-- Floating music toggle button -->
    <MusicToggle v-if="mode === 'public' && musicSrc" />
  </div>
</template>

<style scoped>
.tk-root {
  box-sizing: border-box;
  width: 100%;
  min-height: 100vh;
  margin: 0;
  padding: 0;
  background-color: var(--tk-color-bg, #ffffff);
  color: var(--tk-color-text, #111827);
  font-family: var(--tk-font-body, sans-serif);
  font-size: var(--tk-text-base, 1rem);
  line-height: 1.5;
  container-type: inline-size;
  position: relative;
  overflow-x: hidden;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

.tk-root *,
.tk-root *::before,
.tk-root *::after {
  box-sizing: inherit;
}

.tk-sections-container {
  display: flex;
  flex-direction: column;
  width: 100%;
  margin: 0 auto;
}

.tk-editor-mode {
  user-select: none;
}
</style>
