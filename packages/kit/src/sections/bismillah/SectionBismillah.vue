<script setup lang="ts">
import type { BismillahSection } from '../../schema/index.js'
import { computed } from 'vue'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: BismillahSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const arabicText = 'بِسْمِ ٱللَّٰهِ ٱلرَّحْمَٰنِ ٱلرَّحِيمِ'
const translationText = computed(() => {
  if (!props.section.props.showTranslation) {
    return ''
  }
  return ctx.ui.bismillahTranslation
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-bismillah"
      :class="`tk-bismillah-${section.variant}`"
    >
      <div
        class="tk-bismillah-arabic"
        dir="rtl"
        lang="ar"
      >
        {{ arabicText }}
      </div>
      <p
        v-if="translationText"
        class="tk-bismillah-translation"
      >
        {{ translationText }}
      </p>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-bismillah {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: calc(var(--tk-space) * 0.5);
  text-align: center;
}

.tk-bismillah-arabic {
  font-family: var(--tk-font-display), serif;
  font-size: var(--tk-text-4);
  line-height: 1.6;
  color: var(--tk-color-primary);
  font-weight: 500;
}

.tk-bismillah-calligraphy .tk-bismillah-arabic {
  font-size: var(--tk-text-5);
  letter-spacing: 0.02em;
}

.tk-bismillah-translation {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-muted);
  font-style: italic;
  margin: 0;
  max-width: 480px;
}
</style>
