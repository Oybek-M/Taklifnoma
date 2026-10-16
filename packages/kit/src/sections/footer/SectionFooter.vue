<script setup lang="ts">
import type { FooterSection } from '../../schema/index.js'
import { computed } from 'vue'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: FooterSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const resolvedText = computed(() => {
  if (props.section.props.text) {
    return ctx.resolve(props.section.props.text)
  }
  return ''
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <footer class="tk-footer">
      <p
        v-if="resolvedText"
        class="tk-footer-text"
      >
        {{ resolvedText }}
      </p>

      <div
        v-if="section.props.showBranding"
        class="tk-footer-branding"
      >
        <span class="tk-branding-badge">{{ ctx.ui.branding }}</span>
      </div>
    </footer>
  </SectionShell>
</template>

<style scoped>
.tk-footer {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: calc(var(--tk-space) * 0.75);
  width: 100%;
  text-align: center;
}

.tk-footer-text {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-2);
  color: var(--tk-color-primary);
  margin: 0;
  font-style: italic;
}

.tk-footer-branding {
  margin-top: calc(var(--tk-space) * 0.5);
}

.tk-branding-badge {
  font-family: var(--tk-font-body);
  font-size: 0.75rem;
  color: var(--tk-color-muted);
  opacity: 0.8;
  letter-spacing: 0.05em;
}
</style>
