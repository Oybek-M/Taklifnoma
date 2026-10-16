<script setup lang="ts">
import type { InvitationTextSection } from '../../schema/index.js'
import { computed } from 'vue'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: InvitationTextSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const resolvedGreeting = computed(() => {
  if (!props.section.props.greeting) {
    return ''
  }
  return ctx.resolve(props.section.props.greeting)
})

const resolvedBody = computed(() => {
  return ctx.resolve(props.section.props.body)
})

const resolvedSignature = computed(() => {
  if (!props.section.props.signature) {
    return ''
  }
  return ctx.resolve(props.section.props.signature)
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-invitation-text"
      :class="`tk-invitation-text-${section.variant}`"
    >
      <p
        v-if="resolvedGreeting"
        class="tk-invitation-greeting"
      >
        {{ resolvedGreeting }}
      </p>

      <div class="tk-invitation-body">
        {{ resolvedBody }}
      </div>

      <p
        v-if="resolvedSignature"
        class="tk-invitation-signature"
      >
        {{ resolvedSignature }}
      </p>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-invitation-text {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1);
  text-align: inherit;
  max-width: 540px;
  margin-left: auto;
  margin-right: auto;
}

.tk-invitation-greeting {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  color: var(--tk-color-primary);
  font-weight: 600;
  margin: 0;
}

.tk-invitation-body {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-2);
  line-height: 1.7;
  color: var(--tk-color-text);
  white-space: pre-line;
}

.tk-invitation-signature {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-2);
  color: var(--tk-color-primary);
  font-weight: 500;
  font-style: italic;
  margin: 0;
  margin-top: calc(var(--tk-space) * 0.5);
}

.tk-invitation-text-classic {
  line-height: 1.8;
}

.tk-invitation-text-modern .tk-invitation-body {
  font-size: var(--tk-text-2);
  line-height: 1.6;
}
</style>
