<script setup lang="ts">
import type { Locale } from '@taklifnoma/kit'
import {
  fontFaceCss,
  InvitationRenderer,
  KNOWN_PRESETS,
  samplesForPreset,
} from '@taklifnoma/kit'
import { computed } from 'vue'

if (!import.meta.dev) {
  throw createError({
    statusCode: 404,
    statusMessage: 'Not Found',
    fatal: true,
  })
}

const route = useRoute()

const presetsList = Array.from(KNOWN_PRESETS)

const preset = computed(() => {
  const p = route.query.preset as string
  return KNOWN_PRESETS.has(p) ? p : 'oltin-islimi'
})

const mode = computed<'public' | 'editor'>(() => {
  return route.query.mode === 'editor' ? 'editor' : 'public'
})

const validLocales: readonly string[] = ['uz-Latn', 'uz-Cyrl', 'ru', 'en']
const locale = computed<Locale>(() => {
  const l = route.query.locale as string
  return validLocales.includes(l)
    ? (l as Locale)
    : 'uz-Latn'
})

const guestName = computed(() => {
  return (route.query.guest as string) || 'Jasur va Dilnoza'
})

const hideNav = computed(() => route.query.nav === '0')

const doc = computed(() => samplesForPreset(preset.value))

// Fixed now: 7 days before event start
const fixedNow = computed(() => {
  const start = doc.value.event.parts[0]?.start ?? '2026-10-24T07:00:00+05:00'
  return new Date(start).getTime() - 7 * 24 * 60 * 60 * 1000
})

const fontIds = computed(() => {
  const f = doc.value.theme.fonts
  return [f.display, f.body, f.script].filter(Boolean) as string[]
})

useHead({
  title: computed(() => `Preview: ${preset.value} (${mode.value})`),
  style: [
    {
      id: 'invitation-fonts',
      innerHTML: computed(() => fontFaceCss(fontIds.value, { baseUrl: '/fonts' })),
    },
  ],
})
</script>

<template>
  <div class="preview-container">
    <nav
      v-if="!hideNav"
      class="preview-nav"
      aria-label="Preset switcher"
    >
      <span>Preset:</span>
      <NuxtLink
        v-for="p in presetsList"
        :key="p"
        :to="{ query: { ...route.query, preset: p } }"
        :style="{ fontWeight: p === preset ? 'bold' : 'normal' }"
      >
        {{ p }}
      </NuxtLink>
      <span>|</span>
      <span>Mode:</span>
      <NuxtLink
        :to="{ query: { ...route.query, mode: 'public' } }"
        :style="{ fontWeight: mode === 'public' ? 'bold' : 'normal' }"
      >
        public
      </NuxtLink>
      <NuxtLink
        :to="{ query: { ...route.query, mode: 'editor' } }"
        :style="{ fontWeight: mode === 'editor' ? 'bold' : 'normal' }"
      >
        editor
      </NuxtLink>
    </nav>

    <main class="preview-stage">
      <InvitationRenderer
        :doc="doc"
        :locale="locale"
        :mode="mode"
        :guest-name="guestName"
        :now="fixedNow"
      />
    </main>
  </div>
</template>

<style scoped>
.preview-container {
  min-height: 100vh;
}

.preview-nav {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  padding: 0.5rem 1rem;
  background: #f8f9fa;
  border-bottom: 1px solid #e9ecef;
  font-family: sans-serif;
  font-size: 13px;
}

.preview-stage {
  width: 100%;
}
</style>
