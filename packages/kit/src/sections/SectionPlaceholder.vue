<script setup lang="ts">
import type { Section } from '../schema/index.js'
import { computed } from 'vue'
import SectionShell from '../render/SectionShell.vue'

const props = defineProps<{
  section: Section
  selected?: boolean
}>()

const typeLabel = computed(() => {
  switch (props.section.type) {
    case 'gallery':
      return 'Fotolavhalar'
    case 'rsvp':
      return 'Tashrifni tasdiqlash'
    case 'wishes':
      return 'Ezgu tilaklar'
    default:
      return props.section.type
  }
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div class="tk-placeholder">
      <div class="tk-placeholder-badge">
        {{ typeLabel }}
      </div>
      <p class="tk-placeholder-note">
        (Tez kunda ishga tushadi)
      </p>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-placeholder {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 2rem 1rem;
  border: 1px dashed var(--tk-color-muted, #999);
  border-radius: var(--tk-radius, 12px);
  background-color: var(--tk-color-surface, #fff);
  color: var(--tk-color-muted, #666);
  text-align: center;
}

.tk-placeholder-badge {
  font-family: var(--tk-font-display, serif);
  font-size: 1.125rem;
  font-weight: 600;
  color: var(--tk-color-primary, #333);
}

.tk-placeholder-note {
  font-size: 0.875rem;
  margin: 0;
}
</style>
