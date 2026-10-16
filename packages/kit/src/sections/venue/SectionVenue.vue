<script setup lang="ts">
import type { Part, VenueSection } from '../../schema/index.js'
import { computed } from 'vue'
import { googleCalendarUrl } from '../../links/calendar.js'
import { getMapLinks } from '../../links/maps.js'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'
import TkIcon from '../../render/TkIcon.vue'

const props = defineProps<{
  section: VenueSection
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

function getPartMapLinks(part: Part) {
  const links = getMapLinks(part.venue)
  const yandex = links.yandexRoute ?? links.yandexPin
  const google = links.google
  const twogis = links.twogisWeb ?? links.twogisApp
  return { yandex, google, twogis }
}

function getCalendarHref(part: Part) {
  if (ctx.calendarUrl) {
    return ctx.calendarUrl(part.id)
  }
  return googleCalendarUrl(part, { doc: ctx.doc, locale: ctx.locale })
}
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-venue"
      :class="`tk-venue-${section.variant}`"
    >
      <h2
        v-if="resolvedTitle"
        class="tk-venue-title"
      >
        {{ resolvedTitle }}
      </h2>

      <div class="tk-venue-list">
        <div
          v-for="part in displayedParts"
          :key="part.id"
          class="tk-venue-card"
        >
          <div class="tk-venue-header">
            <span class="tk-venue-part-badge">{{ ctx.resolve(part.label) }}</span>
            <h3 class="tk-venue-name">
              {{ ctx.resolve(part.venue.name) }}
            </h3>
          </div>

          <div class="tk-venue-info">
            <p class="tk-venue-address">
              <span class="tk-info-label">{{ ctx.ui.address }}:</span>
              {{ ctx.resolve(part.venue.address) }}
            </p>

            <p
              v-if="part.venue.landmark"
              class="tk-venue-landmark"
            >
              <span class="tk-info-label">{{ ctx.ui.landmark }}:</span>
              {{ ctx.resolve(part.venue.landmark) }}
            </p>

            <p
              v-if="part.venue.phone"
              class="tk-venue-phone"
            >
              <a
                :href="`tel:${part.venue.phone}`"
                class="tk-phone-link"
              >
                <TkIcon name="phone" />
                <span>{{ part.venue.phone }}</span>
              </a>
            </p>
          </div>

          <!-- Action buttons -->
          <div class="tk-venue-actions">
            <template v-if="section.props.showMapButtons">
              <a
                v-if="getPartMapLinks(part).yandex"
                :href="getPartMapLinks(part).yandex"
                target="_blank"
                rel="noopener noreferrer"
                class="tk-btn tk-btn-map tk-btn-yandex"
              >
                <TkIcon name="map-pin" />
                <span>{{ ctx.ui.mapYandex }}</span>
              </a>

              <a
                v-if="getPartMapLinks(part).google"
                :href="getPartMapLinks(part).google"
                target="_blank"
                rel="noopener noreferrer"
                class="tk-btn tk-btn-map tk-btn-google"
              >
                <TkIcon name="map-pin" />
                <span>{{ ctx.ui.mapGoogle }}</span>
              </a>

              <a
                v-if="getPartMapLinks(part).twogis"
                :href="getPartMapLinks(part).twogis"
                target="_blank"
                rel="noopener noreferrer"
                class="tk-btn tk-btn-map tk-btn-2gis"
              >
                <TkIcon name="map-pin" />
                <span>{{ ctx.ui.mapTwoGis }}</span>
              </a>
            </template>

            <a
              v-if="section.props.showCalendarButton"
              :href="getCalendarHref(part)"
              target="_blank"
              rel="noopener noreferrer"
              class="tk-btn tk-btn-calendar"
            >
              <TkIcon name="calendar" />
              <span>{{ ctx.ui.addToCalendar }}</span>
            </a>
          </div>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-venue {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
}

.tk-venue-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
  text-align: inherit;
}

.tk-venue-list {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
}

.tk-venue-card {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1);
  padding: 1.5rem;
  background-color: var(--tk-color-surface);
  border-radius: var(--tk-radius);
  border: 1px solid rgba(0, 0, 0, 0.05);
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.04);
  text-align: left;
}

.tk-venue-minimal .tk-venue-card {
  background-color: transparent;
  border: none;
  box-shadow: none;
  padding: 0;
}

.tk-venue-header {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.tk-venue-part-badge {
  font-family: var(--tk-font-body);
  font-size: 0.8125rem;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: var(--tk-color-primary);
}

.tk-venue-name {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  color: var(--tk-color-primary);
  font-weight: 600;
  margin: 0;
}

.tk-venue-info {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-text);
}

.tk-venue-address,
.tk-venue-landmark,
.tk-venue-phone {
  margin: 0;
  line-height: 1.5;
}

.tk-info-label {
  font-weight: 600;
  color: var(--tk-color-muted);
  margin-right: 0.25rem;
}

.tk-phone-link {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  color: var(--tk-color-primary);
  text-decoration: none;
  font-weight: 500;
}

.tk-phone-link:hover {
  text-decoration: underline;
}

.tk-venue-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-top: calc(var(--tk-space) * 0.5);
}

.tk-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 0.5rem 1rem;
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 500;
  border-radius: var(--tk-radius);
  text-decoration: none;
  transition: all 0.15s ease;
  min-height: 40px;
}

.tk-btn-map {
  background-color: transparent;
  color: var(--tk-color-primary);
  border: 1px solid var(--tk-color-primary);
}

.tk-btn-map:hover {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary);
}

.tk-btn-calendar {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary);
  border: 1px solid var(--tk-color-primary);
}

.tk-btn-calendar:hover {
  opacity: 0.9;
}
</style>
