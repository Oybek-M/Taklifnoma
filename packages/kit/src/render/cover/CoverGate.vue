<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { formatDate } from '../../datetime/format.js'
import { ORNAMENTS } from '../../theme/ornaments.js'
import { useRendererContext } from '../context.js'

const emit = defineEmits<{
  open: []
}>()

const ctx = useRendererContext()

const isAnimating = ref(false)
const isOpened = ref(false)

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

const coverStyle = computed(() => cover.value?.style ?? 'envelope')

const ornamentSvg = computed(() => {
  const ornamentId = ctx.doc.theme.ornament
  if (ornamentId && ORNAMENTS[ornamentId]) {
    return ORNAMENTS[ornamentId].svg
  }
  return null
})

const monogram = computed(() => {
  if (ctx.doc.kind === 'wedding') {
    const groom = ctx.resolve('{people.groom}').trim()
    const bride = ctx.resolve('{people.bride}').trim()
    const g = groom.charAt(0).toUpperCase()
    const b = bride.charAt(0).toUpperCase()
    if (g && b) return `${g}·${b}`
    if (g || b) return g || b
  }
  const celebrant = ctx.resolve('{people.celebrant}').trim()
  const c = celebrant.charAt(0).toUpperCase()
  return c || '✦'
})

function lockScroll() {
  if (typeof document !== 'undefined') {
    document.body.style.overflow = 'hidden'
  }
}

function unlockScroll() {
  if (typeof document !== 'undefined') {
    document.body.style.overflow = ''
  }
}

function handleOpen() {
  // CRITICAL: Call audio.play() synchronously in the user gesture handler
  if (ctx.audio) {
    void ctx.audio.play()
  }

  // Tapping again skips the animation immediately
  if (isAnimating.value) {
    isOpened.value = true
    isAnimating.value = false
    unlockScroll()
    emit('open')
    return
  }

  isAnimating.value = true

  const isReducedMotion = typeof window !== 'undefined'
    && window.matchMedia('(prefers-reduced-motion: reduce)').matches

  const duration = isReducedMotion ? 400 : 1800

  setTimeout(() => {
    isOpened.value = true
    isAnimating.value = false
    unlockScroll()
    emit('open')
  }, duration)
}

onMounted(() => {
  if (!isOpened.value) {
    lockScroll()
  }
})

onUnmounted(() => {
  unlockScroll()
})
</script>

<template>
  <div
    v-if="!isOpened && cover"
    class="tk-cover-overlay"
    :class="[
      `tk-cover-${coverStyle}`,
      {
        'is-animating': isAnimating,
      },
    ]"
    @click="handleOpen"
  >
    <!-- Envelope Style -->
    <template v-if="coverStyle === 'envelope'">
      <div class="tk-envelope-box">
        <div class="tk-envelope-flap">
          <svg
            class="tk-flap-svg"
            viewBox="0 0 400 80"
            preserveAspectRatio="none"
            aria-hidden="true"
          >
            <path
              d="M 0 0 L 200 80 L 400 0 Z"
              fill="var(--tk-color-surface, #ffffff)"
              stroke="color-mix(in srgb, var(--tk-color-primary, #8c6a2b) 35%, transparent)"
              stroke-width="1"
            />
          </svg>
          <div class="tk-envelope-seal">
            <span>{{ monogram }}</span>
          </div>
        </div>
        <div class="tk-envelope-body">
          <div
            class="tk-cover-card"
            @click.stop
          >
            <p
              v-if="guestText"
              class="tk-cover-guest"
            >
              {{ guestText }}
            </p>
            <div
              v-if="ornamentSvg"
              class="tk-cover-ornament"
              aria-hidden="true"
              v-html="ornamentSvg"
            />
            <h1 class="tk-cover-names">
              {{ namesText }}
            </h1>
            <p
              v-if="formattedDate"
              class="tk-cover-date"
            >
              {{ formattedDate }}
            </p>
            <button
              type="button"
              class="tk-cover-btn tk-cover-button"
              @click="handleOpen"
            >
              {{ buttonText }}
            </button>
          </div>
        </div>
      </div>
    </template>

    <!-- Curtain Style -->
    <template v-else-if="coverStyle === 'curtain'">
      <div class="tk-curtain-panel tk-curtain-left" />
      <div class="tk-curtain-panel tk-curtain-right" />
      <div
        class="tk-cover-card tk-curtain-card"
        @click.stop
      >
        <p
          v-if="guestText"
          class="tk-cover-guest"
        >
          {{ guestText }}
        </p>
        <div
          v-if="ornamentSvg"
          class="tk-cover-ornament"
          aria-hidden="true"
          v-html="ornamentSvg"
        />
        <h1 class="tk-cover-names">
          {{ namesText }}
        </h1>
        <p
          v-if="formattedDate"
          class="tk-cover-date"
        >
          {{ formattedDate }}
        </p>
        <button
          type="button"
          class="tk-cover-btn tk-cover-button"
          @click="handleOpen"
        >
          {{ buttonText }}
        </button>
      </div>
    </template>

    <!-- Simple Fade Style -->
    <template v-else>
      <div
        class="tk-cover-card"
        @click.stop
      >
        <p
          v-if="guestText"
          class="tk-cover-guest"
        >
          {{ guestText }}
        </p>
        <div
          v-if="ornamentSvg"
          class="tk-cover-ornament"
          aria-hidden="true"
          v-html="ornamentSvg"
        />
        <h1 class="tk-cover-names">
          {{ namesText }}
        </h1>
        <p
          v-if="formattedDate"
          class="tk-cover-date"
        >
          {{ formattedDate }}
        </p>
        <button
          type="button"
          class="tk-cover-btn tk-cover-button"
          @click="handleOpen"
        >
          {{ buttonText }}
        </button>
      </div>
    </template>
  </div>
</template>

<style scoped>
.tk-cover-overlay {
  position: fixed;
  inset: 0;
  width: 100vw;
  height: 100vh;
  z-index: 9999;
  background-color: var(--tk-color-bg, #fbf7f0);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 1.5rem;
  box-sizing: border-box;
  overflow: hidden;
  transition: opacity 0.5s ease;
}

.tk-cover-card {
  background-color: var(--tk-color-surface, #ffffff);
  border: 1px solid color-mix(in srgb, var(--tk-color-primary, #8c6a2b) 35%, transparent);
  border-radius: var(--tk-radius, 16px);
  padding: 2.5rem 1.75rem;
  max-width: 400px;
  width: 100%;
  text-align: center;
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.08);
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 1rem;
  z-index: 10;
}

.tk-cover-ornament {
  width: 60%;
  max-width: 220px;
  color: var(--tk-color-primary, #8c6a2b);
  display: flex;
  align-items: center;
  justify-content: center;
  margin-bottom: 0.25rem;
}

.tk-cover-ornament :deep(svg) {
  width: 100%;
  height: auto;
  display: block;
}

.tk-cover-guest {
  font-family: var(--tk-font-body, sans-serif);
  font-size: var(--tk-text-2, 1.125rem);
  color: var(--tk-color-primary, #8c6a2b);
  font-weight: 600;
  margin: 0;
}

.tk-cover-names {
  font-family: var(--tk-font-display, serif);
  font-size: var(--tk-text-4, 2rem);
  color: var(--tk-color-primary, #8c6a2b);
  font-weight: 700;
  margin: 0;
  line-height: 1.2;
}

.tk-cover-date {
  font-family: var(--tk-font-body, sans-serif);
  font-size: var(--tk-text-1, 0.938rem);
  color: var(--tk-color-muted, #6e5e4c);
  margin: 0;
}

.tk-cover-btn {
  margin-top: 0.5rem;
  background-color: var(--tk-color-primary, #8c6a2b);
  color: var(--tk-color-on-primary, #ffffff);
  border: none;
  border-radius: var(--tk-radius, 12px);
  padding: 0.875rem 2rem;
  font-family: var(--tk-font-body, sans-serif);
  font-size: 1rem;
  font-weight: 600;
  cursor: pointer;
  box-shadow: 0 4px 14px rgba(0, 0, 0, 0.12);
  transition: transform 0.15s ease, opacity 0.15s ease;
  min-height: 48px;
}

.tk-cover-btn:hover {
  transform: translateY(-1px);
  opacity: 0.95;
}

.tk-cover-btn:active {
  transform: translateY(1px);
}

/* Envelope Style */
.tk-envelope-box {
  position: relative;
  width: 100%;
  max-width: 400px;
  display: flex;
  flex-direction: column;
  align-items: center;
}

.tk-envelope-flap {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 80px;
  transform-origin: top center;
  transition: transform 0.8s cubic-bezier(0.4, 0, 0.2, 1);
  z-index: 15;
  filter: drop-shadow(0 4px 12px rgba(0, 0, 0, 0.12));
  pointer-events: none;
}

.tk-flap-svg {
  width: 100%;
  height: 100%;
  display: block;
  overflow: visible;
}

.tk-envelope-seal {
  position: absolute;
  bottom: -28px;
  left: 50%;
  transform: translateX(-50%);
  width: 56px;
  height: 56px;
  border-radius: 50%;
  background-color: var(--tk-color-primary, #8c6a2b);
  color: var(--tk-color-on-primary, #ffffff);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.22);
  display: flex;
  align-items: center;
  justify-content: center;
  font-family: var(--tk-font-display, serif);
  font-size: calc(56px * 0.38);
  font-weight: 700;
  letter-spacing: 0.05em;
  white-space: nowrap;
  user-select: none;
  border: 1.5px solid color-mix(in srgb, var(--tk-color-on-primary, #ffffff) 25%, transparent);
  z-index: 20;
}

.tk-envelope-body {
  width: 100%;
  background-color: var(--tk-color-surface, #ffffff);
  border: 1px solid color-mix(in srgb, var(--tk-color-primary, #8c6a2b) 35%, transparent);
  border-radius: var(--tk-radius, 16px);
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.08);
  overflow: hidden;
  box-sizing: border-box;
}

.tk-cover-envelope .tk-cover-card {
  background-color: transparent;
  border: none;
  box-shadow: none;
  padding: calc(80px + 28px + 20px) 1.75rem 2.25rem;
  max-width: 100%;
}

.is-animating.tk-cover-envelope .tk-envelope-flap {
  transform: rotateX(180deg);
}

.is-animating.tk-cover-envelope {
  opacity: 0;
  transition: opacity 0.8s ease 1s;
}

/* Curtain Style */
.tk-curtain-panel {
  position: absolute;
  top: 0;
  bottom: 0;
  width: 50%;
  background-color: var(--tk-color-bg, #fbf7f0);
  transition: transform 1.2s cubic-bezier(0.77, 0, 0.175, 1);
  z-index: 5;
  box-shadow: 0 0 20px rgba(0, 0, 0, 0.1);
}

.tk-curtain-left {
  left: 0;
  transform-origin: left;
}

.tk-curtain-right {
  right: 0;
  transform-origin: right;
}

.is-animating.tk-cover-curtain .tk-curtain-left {
  transform: translateX(-100%);
}

.is-animating.tk-cover-curtain .tk-curtain-right {
  transform: translateX(100%);
}

.is-animating.tk-cover-curtain .tk-curtain-card {
  opacity: 0;
  transform: scale(0.95);
  transition: opacity 0.6s ease, transform 0.6s ease;
}

/* Simple Style */
.is-animating.tk-cover-simple {
  opacity: 0;
  transition: opacity 0.8s ease;
}

@media (prefers-reduced-motion: reduce) {
  .tk-envelope-flap,
  .tk-curtain-left,
  .tk-curtain-right {
    transform: none !important;
  }
  .is-animating {
    opacity: 0 !important;
    transition: opacity 0.4s ease !important;
  }
}
</style>
