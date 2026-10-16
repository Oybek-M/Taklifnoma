<script setup lang="ts">
import type { InvitationDocument, Locale } from '@taklifnoma/kit'
import {
  createFetchServices,
  fontFaceCss,
  getFont,
  InvitationRenderer,
  validateDocument,
} from '@taklifnoma/kit'
import { computed, onMounted, ref } from 'vue'
import {
  buildCanonicalUrl,
  buildMetaDescription,
  buildMetaTitle,
  sanitizeGuestName,
  selectLocale,
} from '../utils/meta.js'

interface PublicSnapshot {
  slug: string
  versionId?: string
  doc: InvitationDocument
  audience?: {
    greeting?: unknown
    maxParty?: number
  }
  assets?: Record<string, { url: string, mime: string }>
}

const route = useRoute()
const config = useRuntimeConfig()
const apiBase = (config.apiInternalBase as string) || 'http://127.0.0.1:5199'
const siteUrl = (config.public?.siteUrl as string) || 'https://taklif.2007.uz'

const slug = computed(() => {
  const value = route.params.slug
  return (Array.isArray(value) ? value[0] : value) ?? ''
})

const groupToken = computed(() => {
  const g = route.query.g
  return typeof g === 'string' ? g : undefined
})

const fetchKey = computed(() => `invitation:${slug.value}:${groupToken.value || 'all'}`)

const reqHeaders = import.meta.server ? useRequestHeaders(['if-none-match']) : undefined

const apiUrl = computed(() => {
  const base = apiBase.replace(/\/+$/, '')
  const gParam = groupToken.value ? `?g=${encodeURIComponent(groupToken.value)}` : ''
  return `${base}/api/public/invitations/${encodeURIComponent(slug.value)}${gParam}`
})

let redirectToNewSlug: string | null = null

const { data: snapshot, error } = await useFetch<PublicSnapshot>(
  apiUrl,
  {
    key: fetchKey.value,
    headers: reqHeaders,
    timeout: 3000,
    retry: 0,
    credentials: 'omit',
    redirect: 'manual',
    onResponse({ response }) {
      if (response.status === 301) {
        const loc = response.headers.get('location') || ''
        const match = loc.match(/\/api\/public\/invitations\/([^?]+)/)
        if (match && match[1]) {
          redirectToNewSlug = match[1]
        }
      }
    },
    onResponseError({ response }) {
      if (response.status === 301) {
        const loc = response.headers.get('location') || ''
        const match = loc.match(/\/api\/public\/invitations\/([^?]+)/)
        if (match && match[1]) {
          redirectToNewSlug = match[1]
        }
      }
    },
  },
)

if (redirectToNewSlug) {
  const query = new URLSearchParams()
  for (const [k, v] of Object.entries(route.query)) {
    if (Array.isArray(v)) {
      for (const item of v) {
        if (item) query.append(k, String(item))
      }
    }
    else if (v) {
      query.append(k, String(v))
    }
  }
  const qStr = query.toString() ? `?${query.toString()}` : ''
  const redirectTarget = `/${redirectToNewSlug}${qStr}`
  if (import.meta.server) {
    const event = useRequestEvent()
    if (event) {
      await sendRedirect(event, redirectTarget, 301)
    }
  }
  await navigateTo(redirectTarget, { redirectCode: 301, external: false })
}

// Determine HTTP error status if any
const httpErrorStatus = computed<number | null>(() => {
  if (!error.value) {
    if (!snapshot.value?.doc) {
      return 404
    }
    return null
  }

  const fetchErr = error.value as { statusCode?: number, response?: { status?: number } } | null
  const code = fetchErr?.statusCode || fetchErr?.response?.status
  if (code === 404) {
    return 404
  }
  if (code === 410) {
    return 410
  }
  if (code === 301) {
    return null // Handled via redirect
  }
  // 5xx, timeout, network error -> 503
  return 503
})

const httpErrorMessage = computed(() => {
  switch (httpErrorStatus.value) {
    case 404:
      return 'Taklifnoma topilmadi'
    case 410:
      return 'Bu taklifnoma muddati tugagan'
    case 503:
    default:
      return 'Vaqtincha mavjud emas, birozdan so\'ng urinib ko\'ring'
  }
})

// Set SSR response status code on server
if (import.meta.server && httpErrorStatus.value) {
  const event = useRequestEvent()
  if (event) {
    setResponseStatus(event, httpErrorStatus.value)
  }
}

// Dev validation check
if (import.meta.dev && snapshot.value?.doc) {
  const res = validateDocument(snapshot.value.doc)
  if (!res.ok || res.issues.length > 0) {
    console.warn('[taklifnoma] Snapshot document has validation issues:', res.issues)
  }
}

// Client-only guest name for SWR cache-sharing
const clientGuestName = ref<string>('')
onMounted(() => {
  if (typeof route.query.to === 'string') {
    clientGuestName.value = sanitizeGuestName(route.query.to)
  }
})

const currentLocale = computed<Locale>(() => {
  const doc = snapshot.value?.doc
  if (!doc) {
    return 'uz-Latn'
  }
  return selectLocale(route.query.lang, doc.locales, doc.defaultLocale)
})

const musicSrc = computed(() => {
  const doc = snapshot.value?.doc
  if (!doc?.music || doc.music.source !== 'upload' || !doc.music.assetId) {
    return undefined
  }
  return snapshot.value?.assets?.[doc.music.assetId]?.url
})

const services = computed(() => {
  return createFetchServices({
    baseUrl: '',
    slug: slug.value,
    groupToken: groupToken.value,
  })
})

function calendarUrl(partId: string): string {
  const gParam = groupToken.value ? `?g=${encodeURIComponent(groupToken.value)}` : ''
  return `/${encodeURIComponent(slug.value)}/calendar/${encodeURIComponent(partId)}.ics${gParam}`
}

// Font styling and preloads
const themeFontIds = computed(() => {
  const fonts = snapshot.value?.doc?.theme?.fonts
  if (!fonts) {
    return []
  }
  return [fonts.display, fonts.body, fonts.script].filter(Boolean) as string[]
})

const displayFont = computed(() => {
  const displayId = snapshot.value?.doc?.theme?.fonts?.display
  return displayId ? getFont(displayId) : undefined
})

const fontStyles = computed(() => {
  if (themeFontIds.value.length === 0) {
    return ''
  }
  return fontFaceCss(themeFontIds.value, { baseUrl: '/fonts' })
})

useHead(() => {
  if (httpErrorStatus.value) {
    return {
      htmlAttrs: { lang: 'uz-Latn' },
    }
  }

  const links: Array<{
    rel: 'preload'
    as: 'font'
    type: 'font/woff2'
    crossorigin: ''
    href: string
  }> = []
  if (displayFont.value && displayFont.value.weights.length > 0) {
    const firstWeight = displayFont.value.weights[0]
    links.push({
      rel: 'preload',
      as: 'font',
      type: 'font/woff2',
      crossorigin: '',
      href: `/fonts/${displayFont.value.id}/${firstWeight}-latin.woff2`,
    })
  }

  return {
    htmlAttrs: {
      lang: currentLocale.value,
    },
    style: fontStyles.value ? [{ innerHTML: fontStyles.value }] : [],
    link: links,
  }
})

// Meta and Open Graph
const metaTitle = computed(() => {
  if (httpErrorStatus.value) {
    return `${httpErrorStatus.value} — ${httpErrorMessage.value}`
  }
  const doc = snapshot.value?.doc
  return doc ? buildMetaTitle(doc, currentLocale.value) : `Taklifnoma — ${slug.value}`
})

const metaDescription = computed(() => {
  if (httpErrorStatus.value) {
    return httpErrorMessage.value
  }
  const doc = snapshot.value?.doc
  return doc ? buildMetaDescription(doc, currentLocale.value) : 'Elektron taklifnoma'
})

const canonicalUrl = computed(() => {
  return buildCanonicalUrl(siteUrl, slug.value)
})

const ogImageUrl = computed(() => {
  const base = siteUrl.replace(/\/+$/, '')
  if (httpErrorStatus.value) {
    return `${base}/og/default.jpg`
  }
  const v = snapshot.value?.versionId
  const params = new URLSearchParams()
  if (v) params.set('v', String(v))
  if (groupToken.value) params.set('g', groupToken.value)
  const qStr = params.toString() ? `?${params.toString()}` : ''
  return `${base}/og/${encodeURIComponent(slug.value)}.jpg${qStr}`
})

useSeoMeta({
  title: () => metaTitle.value,
  description: () => metaDescription.value,
  ogType: 'website',
  ogUrl: () => canonicalUrl.value,
  ogImage: () => ogImageUrl.value,
  ogImageWidth: 1200,
  ogImageHeight: 630,
  ogImageType: 'image/jpeg',
  twitterCard: 'summary_large_image',
  robots: 'noindex, nofollow',
})
</script>

<template>
  <main
    v-if="httpErrorStatus"
    class="tk-error-page"
  >
    <div class="tk-error-card">
      <div class="tk-error-code">
        {{ httpErrorStatus }}
      </div>
      <h1 class="tk-error-message">
        {{ httpErrorMessage }}
      </h1>
      <NuxtLink
        to="/"
        class="tk-error-home"
      >
        Bosh sahifaga qaytish
      </NuxtLink>
    </div>
  </main>
  <main
    v-else-if="snapshot?.doc"
    class="tk-public-page"
  >
    <InvitationRenderer
      :doc="snapshot.doc"
      :locale="currentLocale"
      mode="public"
      :slug="slug"
      :guest-name="clientGuestName"
      :music-src="musicSrc"
      :services="services"
      :calendar-url="calendarUrl"
    />
  </main>
</template>

<style scoped>
.tk-error-page {
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 100vh;
  padding: 1.5rem;
  font-family: system-ui, -apple-system, sans-serif;
  background-color: #fdfbf7;
  color: #1c1917;
}

.tk-error-card {
  max-width: 420px;
  width: 100%;
  text-align: center;
  padding: 2.5rem 1.5rem;
  background: #ffffff;
  border-radius: 16px;
  box-shadow: 0 4px 20px rgba(0, 0, 0, 0.06);
  border: 1px solid rgba(0, 0, 0, 0.05);
}

.tk-error-code {
  font-size: 3.5rem;
  font-weight: 800;
  line-height: 1;
  color: #8b2635;
  margin-bottom: 1rem;
}

.tk-error-message {
  font-size: 1.125rem;
  font-weight: 600;
  color: #292524;
  margin: 0 0 1.5rem;
  line-height: 1.4;
}

.tk-error-home {
  display: inline-block;
  padding: 0.625rem 1.25rem;
  font-size: 0.875rem;
  font-weight: 600;
  color: #ffffff;
  background-color: #8b2635;
  border-radius: 8px;
  text-decoration: none;
  transition: opacity 0.2s;
}

.tk-error-home:hover {
  opacity: 0.9;
}

.tk-public-page {
  min-height: 100vh;
}
</style>
