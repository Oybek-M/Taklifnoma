<script setup lang="ts">
import type { ShareSection } from '../../schema/index.js'
import { computed, nextTick, onMounted, ref } from 'vue'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'
import TkIcon from '../../render/TkIcon.vue'

const props = defineProps<{
  section: ShareSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const copied = ref(false)
const showQr = ref(false)
const qrCanvas = ref<HTMLCanvasElement | null>(null)

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title)
  }
  return ''
})

const currentUrl = ref('')

onMounted(() => {
  if (ctx.services?.shareUrl) {
    currentUrl.value = ctx.services.shareUrl.replace(/[?&]g=[^&]+/, '').replace(/\?$/, '')
  }
  else if (typeof window !== 'undefined') {
    try {
      const u = new URL(window.location.href)
      u.searchParams.delete('g')
      currentUrl.value = u.toString()
    }
    catch {
      currentUrl.value = window.location.href
    }
  }
})

const shareUrl = computed(() => currentUrl.value)

const shareText = computed(() => {
  return ctx.resolve(ctx.doc.event.title)
})

const telegramHref = computed(() => {
  return `https://t.me/share/url?url=${encodeURIComponent(shareUrl.value)}&text=${encodeURIComponent(shareText.value)}`
})

const whatsappHref = computed(() => {
  return `https://wa.me/?text=${encodeURIComponent(`${shareText.value}\n${shareUrl.value}`)}`
})

async function handleCopy() {
  if (typeof navigator !== 'undefined' && navigator.clipboard) {
    try {
      await navigator.clipboard.writeText(shareUrl.value)
      copied.value = true
      setTimeout(() => {
        copied.value = false
      }, 2500)
    }
    catch {
      // fallback
    }
  }
}

async function handleOpenQr() {
  showQr.value = true
  await nextTick()
  if (qrCanvas.value) {
    try {
      const QRCode = await import('qrcode')
      await QRCode.toCanvas(qrCanvas.value, shareUrl.value, {
        width: 200,
        margin: 2,
        color: {
          dark: '#000000',
          light: '#ffffff',
        },
      })
    }
    catch (e) {
      console.error('Failed to render QR code', e)
    }
  }
}

function handleCloseQr() {
  showQr.value = false
}
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div class="tk-share">
      <h2
        v-if="resolvedTitle"
        class="tk-share-title"
      >
        {{ resolvedTitle }}
      </h2>

      <div class="tk-share-buttons">
        <template
          v-for="channel in section.props.channels"
          :key="channel"
        >
          <a
            v-if="channel === 'telegram'"
            :href="telegramHref"
            target="_blank"
            rel="noopener noreferrer"
            class="tk-btn tk-btn-tg"
          >
            <TkIcon name="telegram" />
            <span>{{ ctx.ui.shareTelegram }}</span>
          </a>

          <a
            v-else-if="channel === 'whatsapp'"
            :href="whatsappHref"
            target="_blank"
            rel="noopener noreferrer"
            class="tk-btn tk-btn-wa"
          >
            <TkIcon name="whatsapp" />
            <span>{{ ctx.ui.shareWhatsApp }}</span>
          </a>

          <button
            v-else-if="channel === 'copy'"
            type="button"
            class="tk-btn tk-btn-copy"
            @click="handleCopy"
          >
            <TkIcon name="copy" />
            <span>{{ copied ? ctx.ui.shareCopied : ctx.ui.shareCopy }}</span>
          </button>

          <button
            v-else-if="channel === 'qr'"
            type="button"
            class="tk-btn tk-btn-qr"
            @click="handleOpenQr"
          >
            <TkIcon name="qr" />
            <span>{{ ctx.ui.shareQr }}</span>
          </button>
        </template>
      </div>

      <!-- QR Dialog -->
      <div
        v-if="showQr"
        class="tk-qr-backdrop"
        @click.self="handleCloseQr"
      >
        <div class="tk-qr-dialog">
          <h3 class="tk-qr-title">
            {{ ctx.ui.shareQr }}
          </h3>
          <canvas
            ref="qrCanvas"
            class="tk-qr-canvas"
          />
          <button
            type="button"
            class="tk-btn tk-btn-close"
            @click="handleCloseQr"
          >
            {{ ctx.ui.qrClose }}
          </button>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-share {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: calc(var(--tk-space) * 1);
  width: 100%;
}

.tk-share-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
  text-align: inherit;
}

.tk-share-buttons {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 0.5rem;
}

.tk-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 0.5rem 1rem;
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 500;
  border-radius: var(--tk-radius);
  text-decoration: none;
  background-color: var(--tk-color-surface);
  color: var(--tk-color-primary);
  border: 1px solid var(--tk-color-primary);
  cursor: pointer;
  transition: all 0.15s ease;
  min-height: 40px;
}

.tk-btn:hover {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary);
}

.tk-qr-backdrop {
  position: fixed;
  inset: 0;
  background-color: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
  padding: 1rem;
}

.tk-qr-dialog {
  background-color: #ffffff;
  padding: 1.5rem;
  border-radius: var(--tk-radius);
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 1rem;
  box-shadow: 0 10px 25px rgba(0, 0, 0, 0.2);
  max-width: 280px;
  width: 100%;
}

.tk-qr-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-2);
  color: #111827;
  margin: 0;
}

.tk-qr-canvas {
  width: 200px !important;
  height: 200px !important;
}

.tk-btn-close {
  width: 100%;
}
</style>
