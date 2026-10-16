<script setup lang="ts">
import { computed } from 'vue'
import { ICONS, type IconName } from './icons.js'

const props = defineProps<{
  name: IconName
}>()

// Safe static SVGs: ICONS entries are pre-defined compile-time constants from icons.ts
// and never contain or evaluate user data.
const svg = computed(() => ICONS[props.name] ?? '')
</script>

<template>
  <span
    class="tk-icon"
    aria-hidden="true"
    v-html="svg"
  />
</template>

<style scoped>
.tk-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 1.1em;
  height: 1.1em;
  line-height: 1;
  flex-shrink: 0;
  vertical-align: -0.15em;
}

.tk-icon :deep(svg) {
  width: 100%;
  height: 100%;
  display: block;
}
</style>
