<script setup lang="ts">
import { computed } from 'vue'
import { formatDate } from '../../datetime/format.js'
import { useRendererContext } from '../context.js'

const ctx = useRendererContext()

const cover = computed(() => ctx.doc.cover)
const firstPart = computed(() => ctx.doc.event.parts[0])

const formattedDate = computed(() => {
  if (!firstPart.value) {
    return ''
  }
  return formatDate(firstPart.value.start, ctx.locale)
})

const namesText = computed(() => {
  if (ctx.doc.kind === 'wedding') {
    return ctx.resolve('{people.groom} & {people.bride}')
  }
  return ctx.resolve('{people.celebrant}')
})

const guestText = computed(() => {
  if (!cover.value?.showGuestName) {
    return ''
  }
  return ctx.resolve('{guest}')
})

const buttonText = computed(() => {
  if (cover.value?.buttonText) {
    return ctx.resolve(cover.value.buttonText)
  }
  return ctx.ui.coverButton
})
</script>

<template>
  <div
    v-if="cover"
    class="tk-cover-preview-strip"
  >
    <div class="tk-strip-badge">
      {{ ctx.ui.coverPreview }}
    </div>
    <div class="tk-strip-content">
      <span
        v-if="guestText"
        class="tk-strip-guest"
      >{{ guestText }} •</span>
      <span class="tk-strip-names">{{ namesText }}</span>
      <span
        v-if="formattedDate"
        class="tk-strip-date"
      >• {{ formattedDate }}</span>
      <span class="tk-strip-btn">[{{ buttonText }}]</span>
    </div>
  </div>
</template>

<style scoped>
.tk-cover-preview-strip {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.75rem;
  padding: 0.5rem 1rem;
  background-color: var(--tk-color-surface, #ffffff);
  border-bottom: 1px dashed var(--tk-color-muted, #999999);
  font-family: var(--tk-font-body, sans-serif);
  font-size: 0.8125rem;
  color: var(--tk-color-text, #333333);
}

.tk-strip-badge {
  background-color: var(--tk-color-primary, #8c6a2b);
  color: var(--tk-color-on-primary, #ffffff);
  font-weight: 600;
  padding: 0.125rem 0.5rem;
  border-radius: 4px;
  font-size: 0.75rem;
  text-transform: uppercase;
}

.tk-strip-content {
  display: flex;
  align-items: center;
  gap: 0.35rem;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.tk-strip-names {
  font-weight: 600;
  color: var(--tk-color-primary);
}

.tk-strip-btn {
  color: var(--tk-color-muted);
}
</style>
