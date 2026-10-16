<script setup lang="ts">
import type { Section } from '../schema/index.js'
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { ORNAMENTS } from '../theme/ornaments.js'
import { useRendererContext } from './context.js'

const props = withDefaults(defineProps<{
  section: Section
  selected?: boolean
}>(), {
  selected: false,
})

const emit = defineEmits<{
  select: [sectionId: string]
}>()

const ctx = useRendererContext()
const sectionEl = ref<HTMLElement | null>(null)
const isInView = ref(false)

let observer: IntersectionObserver | null = null

onMounted(() => {
  if (typeof window === 'undefined' || !('IntersectionObserver' in window)) {
    isInView.value = true
    return
  }

  // If motion is off or reduced motion requested, mark visible immediately
  if (ctx.doc.theme.motion === 'off' || window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    isInView.value = true
    return
  }

  observer = new IntersectionObserver((entries) => {
    for (const entry of entries) {
      if (entry.isIntersecting) {
        isInView.value = true
        if (observer && sectionEl.value) {
          observer.unobserve(sectionEl.value)
        }
      }
    }
  }, { threshold: 0.1 })

  if (sectionEl.value) {
    observer.observe(sectionEl.value)
  }
})

onUnmounted(() => {
  if (observer) {
    observer.disconnect()
    observer = null
  }
})

const bgStyle = computed(() => {
  const bg = props.section.style?.bg
  if (!bg) {
    return {}
  }
  const styles: Record<string, string> = {}

  if (bg.kind === 'token') {
    styles.backgroundColor = `var(--tk-color-${bg.token})`
  }
  else if (bg.kind === 'color') {
    styles.backgroundColor = bg.color
  }
  else if (bg.kind === 'image') {
    const url = ctx.assetUrl(bg.image.assetId)
    styles.backgroundImage = `url(${url})`
    styles.backgroundSize = 'cover'
    styles.backgroundPosition = 'center'
    if (bg.overlay !== undefined) {
      styles.boxShadow = `inset 0 0 0 2000px rgba(0, 0, 0, ${bg.overlay})`
    }
  }

  return styles
})

const padClass = computed(() => `tk-pad-${props.section.style?.pad ?? 'md'}`)
const alignClass = computed(() => `tk-align-${props.section.style?.align ?? 'center'}`)
const animClass = computed(() => {
  if (ctx.doc.theme.motion === 'off') {
    return 'tk-anim-none'
  }
  return `tk-anim-${props.section.style?.anim ?? 'none'}`
})

const ornamentSvg = computed(() => {
  const ornamentId = ctx.doc.theme.ornament ?? 'islimi-1'
  return ORNAMENTS[ornamentId]?.svg ?? ORNAMENTS['islimi-1']?.svg ?? ''
})

function handleClick(e: MouseEvent) {
  if (ctx.mode === 'editor') {
    e.preventDefault()
    emit('select', props.section.id)
    ctx.emitSelect?.(props.section.id)
  }
}

function handleKeyDown(e: KeyboardEvent) {
  if (ctx.mode === 'editor' && (e.key === 'Enter' || e.key === ' ')) {
    e.preventDefault()
    emit('select', props.section.id)
    ctx.emitSelect?.(props.section.id)
  }
}
</script>

<template>
  <section
    :id="`section-${section.id}`"
    ref="sectionEl"
    class="tk-section"
    :class="[
      padClass,
      alignClass,
      animClass,
      {
        'tk-in': isInView,
        'tk-selected': selected && ctx.mode === 'editor',
        'tk-hidden': !section.visible && ctx.mode === 'editor',
        'tk-editor-item': ctx.mode === 'editor',
      },
    ]"
    :style="bgStyle"
    :tabindex="ctx.mode === 'editor' ? 0 : undefined"
    @click="handleClick"
    @keydown="handleKeyDown"
  >
    <div
      v-if="!section.visible && ctx.mode === 'editor'"
      class="tk-hidden-badge"
    >
      {{ ctx.ui.hiddenBadge }}
    </div>

    <div class="tk-section-content">
      <slot />
    </div>

    <!-- Divider -->
    <div
      v-if="section.style?.divider && section.style.divider !== 'none'"
      class="tk-divider"
    >
      <hr
        v-if="section.style.divider === 'line'"
        class="tk-divider-line"
      >
      <!-- Static kit ornament SVG constants are permitted per task spec -->
      <!-- eslint-disable-next-line vue/no-v-html -->
      <div
        v-else-if="section.style.divider === 'ornament' && ornamentSvg"
        class="tk-divider-ornament"
        v-html="ornamentSvg"
      />
    </div>
  </section>
</template>

<style scoped>
.tk-section {
  position: relative;
  box-sizing: border-box;
  width: 100%;
  color: var(--tk-color-text);
  outline: none;
}

/* Padding variants */
.tk-pad-none {
  padding: 0 1rem;
}

.tk-pad-sm {
  padding: calc(var(--tk-space) * 0.75) 1.25rem;
}

.tk-pad-md {
  padding: calc(var(--tk-space) * 1.5) 1.5rem;
}

.tk-pad-lg {
  padding: calc(var(--tk-space) * 2.25) 1.5rem;
}

.tk-pad-xl {
  padding: calc(var(--tk-space) * 3) 2rem;
}

/* Alignment variants */
.tk-align-start {
  text-align: left;
}

.tk-align-center {
  text-align: center;
}

.tk-align-end {
  text-align: right;
}

.tk-section-content {
  width: 100%;
  max-width: 640px;
  margin-left: auto;
  margin-right: auto;
}

/* Dividers */
.tk-divider {
  display: flex;
  justify-content: center;
  align-items: center;
  margin-top: calc(var(--tk-space) * 1.5);
  margin-bottom: 0;
}

.tk-divider-line {
  width: 80px;
  border: 0;
  border-top: 1px solid var(--tk-color-muted);
  opacity: 0.3;
  margin: 0;
}

.tk-divider-ornament {
  display: flex;
  justify-content: center;
  align-items: center;
  max-width: 180px;
  height: 24px;
  color: var(--tk-color-primary);
  opacity: 0.85;
}

.tk-divider-ornament :deep(svg) {
  width: 100%;
  height: 100%;
  display: block;
}

/* Editor mode styles */
.tk-editor-item {
  cursor: pointer;
  transition: outline 0.15s ease;
}

.tk-editor-item:hover {
  outline: 1px dashed var(--tk-color-primary);
  outline-offset: -1px;
}

.tk-selected {
  outline: 2px solid var(--tk-color-primary) !important;
  outline-offset: -2px;
}

.tk-hidden {
  opacity: 0.45;
}

.tk-hidden-badge {
  position: absolute;
  top: 0.5rem;
  left: 0.5rem;
  background-color: var(--tk-color-muted);
  color: var(--tk-color-bg);
  font-size: 0.75rem;
  font-weight: 500;
  padding: 0.125rem 0.5rem;
  border-radius: 4px;
  z-index: 10;
}

.tk-anim-fade,
.tk-anim-fade-up,
.tk-anim-zoom {
  transition-property: opacity, transform;
  transition-duration: var(--tk-motion-duration, 600ms);
  transition-timing-function: cubic-bezier(0.16, 1, 0.3, 1);
}

.tk-in {
  opacity: 1;
  transform: none;
}

@media (prefers-reduced-motion: reduce) {
  .tk-anim-fade-up,
  .tk-anim-zoom {
    transform: none !important;
  }
}
</style>

<style>
/* Animation styles:
   Content is visible without JS (SSR).
   When mounted, root gets .tk-js class, which triggers initial hidden state.
   Non-scoped style block ensures .tk-root.tk-js is not transformed into a root opacity:0 rule.
*/
.tk-root.tk-js .tk-anim-fade:not(.tk-in) {
  opacity: 0;
}

.tk-root.tk-js .tk-anim-fade-up:not(.tk-in) {
  opacity: 0;
  transform: translateY(var(--tk-motion-distance, 12px));
}

.tk-root.tk-js .tk-anim-zoom:not(.tk-in) {
  opacity: 0;
  transform: scale(0.96);
}

@media (prefers-reduced-motion: reduce) {
  .tk-root.tk-js .tk-anim-fade-up:not(.tk-in),
  .tk-root.tk-js .tk-anim-zoom:not(.tk-in) {
    transform: none !important;
  }
}
</style>
