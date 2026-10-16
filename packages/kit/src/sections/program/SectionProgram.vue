<script setup lang="ts">
import type { LocalizedText, ProgramSection } from '../../schema/index.js'
import { computed } from 'vue'
import { formatTime } from '../../datetime/format.js'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: ProgramSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title)
  }
  return ''
})

const displayedParts = computed(() => {
  const parts = ctx.doc.event.parts
  if (props.section.props.partIds && props.section.props.partIds.length > 0) {
    return parts.filter(p => props.section.props.partIds!.includes(p.id))
  }
  return parts
})

function getVenueName(part: { venue?: { name: LocalizedText } }) {
  if (!props.section.props.showVenue || !part.venue) {
    return ''
  }
  return ctx.resolve(part.venue.name)
}
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-program"
      :class="`tk-program-${section.variant}`"
    >
      <h2
        v-if="resolvedTitle"
        class="tk-program-title"
      >
        {{ resolvedTitle }}
      </h2>

      <div class="tk-program-list">
        <div
          v-for="part in displayedParts"
          :key="part.id"
          class="tk-program-item"
        >
          <div class="tk-program-time-badge">
            <time :datetime="part.start">{{ formatTime(part.start) }}</time>
          </div>

          <div class="tk-program-details">
            <h3 class="tk-program-part-title">
              {{ ctx.resolve(part.label) }}
            </h3>

            <p
              v-if="getVenueName(part)"
              class="tk-program-part-venue"
            >
              📍 {{ getVenueName(part) }}
            </p>

            <p
              v-if="part.note"
              class="tk-program-part-note"
            >
              {{ ctx.resolve(part.note) }}
            </p>
          </div>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-program {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
}

.tk-program-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
  text-align: inherit;
}

.tk-program-list {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1);
  width: 100%;
}

.tk-program-timeline .tk-program-list {
  position: relative;
  padding-left: 2rem;
  border-left: 2px solid var(--tk-color-muted);
  border-left-color: rgba(0, 0, 0, 0.1);
  margin-left: 1rem;
}

.tk-program-timeline .tk-program-item::before {
  content: '';
  position: absolute;
  left: -2.35rem;
  top: 0.5rem;
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background-color: var(--tk-color-primary);
}

.tk-program-item {
  position: relative;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  text-align: left;
}

.tk-program-cards .tk-program-item {
  padding: 1.25rem;
  background-color: var(--tk-color-surface);
  border-radius: var(--tk-radius);
  border: 1px solid rgba(0, 0, 0, 0.05);
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.03);
}

.tk-program-time-badge {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-2);
  font-weight: 700;
  color: var(--tk-color-primary);
}

.tk-program-part-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-2);
  font-weight: 600;
  color: var(--tk-color-text);
  margin: 0;
}

.tk-program-part-venue {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-muted);
  margin: 0.25rem 0 0 0;
}

.tk-program-part-note {
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  color: var(--tk-color-text);
  margin: 0.25rem 0 0 0;
  font-style: italic;
}
</style>
