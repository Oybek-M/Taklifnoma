<script setup lang="ts">
import type { CountdownSection } from '../../schema/index.js'
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { getCountdown } from '../../datetime/countdown.js'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: CountdownSection
  selected?: boolean
}>()

const ctx = useRendererContext()
const countdownEl = ref<HTMLElement | null>(null)
const currentNow = ref<number>(ctx.now ?? Date.now())
const isVisible = ref(false)

let timer: ReturnType<typeof setInterval> | null = null
let observer: IntersectionObserver | null = null

const part = computed(() => {
  if (props.section.props.partId) {
    return ctx.doc.event.parts.find(p => p.id === props.section.props.partId)
  }
  return ctx.doc.event.parts[0]
})

const countdown = computed(() => {
  if (!part.value) {
    return { done: true, days: 0, hours: 0, minutes: 0, seconds: 0, totalSeconds: 0 }
  }
  return getCountdown(part.value.start, currentNow.value)
})

function startTimer() {
  if (timer || countdown.value.done || ctx.now !== undefined) {
    return
  }
  timer = setInterval(() => {
    currentNow.value = Date.now()
    if (countdown.value.done && timer) {
      clearInterval(timer)
      timer = null
    }
  }, 1000)
}

function stopTimer() {
  if (timer) {
    clearInterval(timer)
    timer = null
  }
}

onMounted(() => {
  if (ctx.now !== undefined) {
    return
  }

  if (typeof window !== 'undefined' && 'IntersectionObserver' in window) {
    observer = new IntersectionObserver((entries) => {
      for (const entry of entries) {
        isVisible.value = entry.isIntersecting
        if (entry.isIntersecting) {
          currentNow.value = Date.now()
          startTimer()
        }
        else {
          stopTimer()
        }
      }
    })
    if (countdownEl.value) {
      observer.observe(countdownEl.value)
    }
  }
  else {
    startTimer()
  }
})

onUnmounted(() => {
  stopTimer()
  if (observer) {
    observer.disconnect()
    observer = null
  }
})

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title, part.value?.id)
  }
  return ''
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      ref="countdownEl"
      class="tk-countdown"
      :class="`tk-countdown-${section.variant}`"
    >
      <h2
        v-if="resolvedTitle"
        class="tk-countdown-title"
      >
        {{ resolvedTitle }}
      </h2>

      <div
        v-if="countdown.done"
        class="tk-countdown-done"
      >
        <p class="tk-countdown-done-msg">
          {{ ctx.ui.countdownDone }}
        </p>
      </div>

      <div
        v-else
        class="tk-countdown-units"
      >
        <div class="tk-countdown-item">
          <span class="tk-countdown-num">{{ String(countdown.days).padStart(2, '0') }}</span>
          <span class="tk-countdown-lbl">{{ ctx.ui.countdownDays }}</span>
        </div>
        <span class="tk-countdown-sep">:</span>
        <div class="tk-countdown-item">
          <span class="tk-countdown-num">{{ String(countdown.hours).padStart(2, '0') }}</span>
          <span class="tk-countdown-lbl">{{ ctx.ui.countdownHours }}</span>
        </div>
        <span class="tk-countdown-sep">:</span>
        <div class="tk-countdown-item">
          <span class="tk-countdown-num">{{ String(countdown.minutes).padStart(2, '0') }}</span>
          <span class="tk-countdown-lbl">{{ ctx.ui.countdownMinutes }}</span>
        </div>
        <span class="tk-countdown-sep">:</span>
        <div class="tk-countdown-item">
          <span class="tk-countdown-num">{{ String(countdown.seconds).padStart(2, '0') }}</span>
          <span class="tk-countdown-lbl">{{ ctx.ui.countdownSeconds }}</span>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-countdown {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: calc(var(--tk-space) * 1);
  width: 100%;
}

.tk-countdown-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
  text-align: inherit;
}

.tk-countdown-units {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
}

.tk-countdown-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  min-width: 60px;
}

.tk-countdown-boxes .tk-countdown-item {
  background-color: var(--tk-color-surface);
  border: 1px solid rgba(0, 0, 0, 0.06);
  border-radius: var(--tk-radius);
  padding: 0.75rem 0.5rem;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.04);
}

.tk-countdown-num {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-4);
  font-weight: 700;
  color: var(--tk-color-primary);
  line-height: 1;
}

.tk-countdown-lbl {
  font-family: var(--tk-font-body);
  font-size: 0.75rem;
  color: var(--tk-color-muted);
  text-transform: uppercase;
  letter-spacing: 0.05em;
  margin-top: 0.25rem;
}

.tk-countdown-sep {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  color: var(--tk-color-muted);
  font-weight: 600;
  margin-top: -0.5rem;
}

.tk-countdown-inline .tk-countdown-sep {
  margin-top: 0;
}

.tk-countdown-done {
  padding: 1rem 1.5rem;
  background-color: var(--tk-color-surface);
  border-radius: var(--tk-radius);
  color: var(--tk-color-primary);
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
}

.tk-countdown-done-msg {
  margin: 0;
}
</style>
