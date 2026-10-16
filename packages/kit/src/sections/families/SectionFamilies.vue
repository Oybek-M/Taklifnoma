<script setup lang="ts">
import type { FamiliesSection } from '../../schema/index.js'
import { computed } from 'vue'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: FamiliesSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title)
  }
  return ''
})

const hosts = computed(() => ctx.doc.event.hosts ?? [])
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-families"
      :class="`tk-families-${section.variant}`"
    >
      <h2
        v-if="resolvedTitle"
        class="tk-families-title"
      >
        {{ resolvedTitle }}
      </h2>

      <div class="tk-families-grid">
        <div
          v-for="(host, idx) in hosts"
          :key="idx"
          class="tk-family-card"
        >
          <h3 class="tk-family-label">
            {{ ctx.resolve(host.label) }}
          </h3>

          <ul
            v-if="section.props.showMembers && host.members && host.members.length > 0"
            class="tk-family-members"
          >
            <li
              v-for="(member, mIdx) in host.members"
              :key="mIdx"
              class="tk-family-member"
            >
              <span class="tk-member-name">{{ ctx.resolve(member) }}</span>
            </li>
          </ul>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-families {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1);
  width: 100%;
}

.tk-families-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
  text-align: inherit;
}

.tk-families-grid {
  display: grid;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
}

.tk-families-columns .tk-families-grid {
  grid-template-columns: 1fr;
}

@container (min-width: 480px) {
  .tk-families-columns .tk-families-grid {
    grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  }
}

.tk-families-stacked .tk-families-grid {
  grid-template-columns: 1fr;
}

.tk-family-card {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 0.5);
  padding: calc(var(--tk-space) * 1);
  background-color: var(--tk-color-surface);
  border-radius: var(--tk-radius);
  border: 1px solid rgba(0, 0, 0, 0.05);
}

.tk-family-label {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-2);
  color: var(--tk-color-primary);
  font-weight: 600;
  margin: 0;
}

.tk-family-members {
  list-style: none;
  padding: 0;
  margin: 0;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.tk-family-member {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-text);
}

.tk-member-note {
  color: var(--tk-color-muted);
  font-size: 0.85em;
  margin-left: 0.25rem;
}
</style>
