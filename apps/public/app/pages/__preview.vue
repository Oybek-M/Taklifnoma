<script setup lang="ts">
import type { InvitationServices, Locale, WishItem } from '@taklifnoma/kit'
import {
  fontFaceCss,
  InvitationRenderer,
  KNOWN_PRESETS,
  samplesForPreset,
} from '@taklifnoma/kit'
import { computed, onMounted } from 'vue'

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

const rsvpState = computed(() => (route.query.rsvp as string) || 'default')

const doc = computed(() => {
  const base = samplesForPreset(preset.value)
  if (rsvpState.value === 'closed') {
    return {
      ...base,
      event: {
        ...base.event,
        rsvp: {
          ...base.event.rsvp,
          deadline: '2026-10-10',
        },
      },
    }
  }
  return base
})

// Fixed now:
const fixedNow = computed(() => {
  if (rsvpState.value === 'closed') {
    return Date.parse('2026-10-15T12:00:00+05:00')
  }
  const start = doc.value.event.parts[0]?.start ?? '2026-10-24T07:00:00+05:00'
  return new Date(start).getTime() - 7 * 24 * 60 * 60 * 1000
})

const fontIds = computed(() => {
  const f = doc.value.theme.fonts
  return [f.display, f.body, f.script].filter(Boolean) as string[]
})

const sampleWishes: WishItem[] = [
  {
    id: 'w-1',
    name: 'Dilshod va Madina',
    message: 'Ikki yoshga chin qalbimizdan baxt-saodat tilaymiz! Qoʻsha qaringlar, xonadoningiz doimo quvonch va fayzga toʻla boʻlsin.',
    createdAt: '2026-10-18T10:30:00+05:00',
  },
  {
    id: 'w-2',
    name: 'Rustam ota',
    message: 'Toʻylar muborak boʻlsin! Kelin-kuyov bir-biringizga suyanchiq, xonadoningizga munosib farzandlar boʻlinglar.',
    createdAt: '2026-10-18T11:15:00+05:00',
  },
  {
    id: 'w-3',
    name: 'Anvarning universitetdagi doʻstlari',
    message: 'Doʻstim, yangi hayot ostonasi muborak! Baxtli oilalardan boʻlinglar.',
    createdAt: '2026-10-18T14:00:00+05:00',
  },
]

const fakeServices: InvitationServices = {
  submitRsvp: async () => {
    return { id: 'mock-rsvp-1', editToken: 'mock-edit-token' }
  },
  updateRsvp: async () => {},
  submitWish: async () => {
    return { id: `wish-${Date.now()}`, status: 'Approved' }
  },
  listWishes: async () => {
    return { items: sampleWishes, nextCursor: undefined }
  },
}

onMounted(() => {
  if (typeof window !== 'undefined' && window.localStorage) {
    if (rsvpState.value === 'thankyou') {
      window.localStorage.setItem('tk:rsvp:preview', JSON.stringify({
        id: 'mock-rsvp-1',
        editToken: 'mock-token',
        answer: {
          name: guestName.value,
          attending: 'yes',
          partySize: 2,
        },
      }))
    }
    else {
      window.localStorage.removeItem('tk:rsvp:preview')
    }
  }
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
        :services="fakeServices"
        slug="preview"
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
