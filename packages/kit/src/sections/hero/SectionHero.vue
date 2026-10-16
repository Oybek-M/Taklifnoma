<script setup lang="ts">
import type { HeroSection } from '../../schema/index.js'
import { computed } from 'vue'
import { formatDate } from '../../datetime/format.js'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'
import { ORNAMENTS } from '../../theme/ornaments.js'

const props = defineProps<{
  section: HeroSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const part = computed(() => {
  if (props.section.props.partId) {
    return ctx.doc.event.parts.find(p => p.id === props.section.props.partId)
  }
  return ctx.doc.event.parts[0]
})

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title, part.value?.id)
  }
  if (ctx.doc.kind === 'wedding') {
    return ctx.resolve('{people.groom} & {people.bride}', part.value?.id)
  }
  return ctx.resolve('{people.celebrant}', part.value?.id)
})

const resolvedSubtitle = computed(() => {
  if (!props.section.props.subtitle) {
    return ''
  }
  return ctx.resolve(props.section.props.subtitle, part.value?.id)
})

const formattedDate = computed(() => {
  if (!props.section.props.showDate || !part.value) {
    return ''
  }
  return formatDate(part.value.start, ctx.locale)
})

const photoUrl = computed(() => {
  if (!props.section.props.photo) {
    return ''
  }
  return ctx.assetUrl(props.section.props.photo.assetId)
})

const effectiveVariant = computed(() => {
  if (!photoUrl.value) {
    return 'text-only'
  }
  return props.section.variant
})

const ornamentSvg = computed(() => {
  const ornamentId = ctx.doc.theme.ornament ?? 'islimi-1'
  return ORNAMENTS[ornamentId]?.svg ?? ORNAMENTS['islimi-1']?.svg ?? ''
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-hero"
      :class="`tk-hero-${effectiveVariant}`"
    >
      <div
        v-if="photoUrl && effectiveVariant !== 'text-only'"
        class="tk-hero-media"
      >
        <img
          :src="photoUrl"
          :alt="resolvedTitle"
          class="tk-hero-img"
          loading="eager"
        >
      </div>

      <div class="tk-hero-body">
        <!-- eslint-disable-next-line vue/no-v-html -->
        <div
          v-if="ornamentSvg"
          class="tk-hero-top-ornament"
          v-html="ornamentSvg"
        />

        <p
          v-if="resolvedSubtitle"
          class="tk-hero-subtitle"
        >
          {{ resolvedSubtitle }}
        </p>

        <h1 class="tk-hero-title">
          {{ resolvedTitle }}
        </h1>

        <div
          v-if="formattedDate"
          class="tk-hero-date"
        >
          <time :datetime="part?.start">{{ formattedDate }}</time>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-hero {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
}

.tk-hero-top-ornament {
  max-width: 140px;
  height: 20px;
  color: var(--tk-color-primary);
  opacity: 0.8;
  margin-bottom: calc(var(--tk-space) * 0.5);
}

.tk-hero-top-ornament :deep(svg) {
  width: 100%;
  height: 100%;
}

.tk-hero-media {
  width: 100%;
  display: flex;
  justify-content: center;
}

.tk-hero-img {
  display: block;
  width: 100%;
  max-width: 480px;
  height: auto;
  object-fit: cover;
  border-radius: var(--tk-radius);
  box-shadow: 0 4px 20px rgba(0, 0, 0, 0.08);
}

.tk-hero-photo-arch .tk-hero-img {
  aspect-ratio: 4 / 5;
  border-top-left-radius: 999px;
  border-top-right-radius: 999px;
  border-bottom-left-radius: var(--tk-radius);
  border-bottom-right-radius: var(--tk-radius);
}

.tk-hero-photo-full .tk-hero-img {
  aspect-ratio: 16 / 10;
  border-radius: var(--tk-radius);
}

.tk-hero-body {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: calc(var(--tk-space) * 0.5);
  text-align: inherit;
}

.tk-hero-subtitle {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-muted);
  text-transform: uppercase;
  letter-spacing: 0.15em;
  margin: 0;
}

.tk-hero-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-5);
  font-weight: 600;
  line-height: 1.15;
  color: var(--tk-color-primary);
  margin: 0;
  white-space: pre-line;
}

.tk-hero-date {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-2);
  color: var(--tk-color-text);
  margin-top: calc(var(--tk-space) * 0.25);
  font-weight: 500;
}

@container (min-width: 480px) {
  .tk-hero-title {
    font-size: calc(var(--tk-text-5) * 1.15);
  }
}
</style>
