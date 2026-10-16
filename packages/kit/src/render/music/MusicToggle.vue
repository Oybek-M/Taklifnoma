<script setup lang="ts">
import { useRendererContext } from '../context.js'

const ctx = useRendererContext()
</script>

<template>
  <button
    v-if="ctx.audio && ctx.audio.isAvailable.value"
    type="button"
    class="tk-music-toggle"
    :class="{ 'is-playing': ctx.audio.isPlaying.value }"
    :aria-label="ctx.ui.musicToggle"
    @click="ctx.audio.toggle"
  >
    <span
      v-if="ctx.audio.isPlaying.value"
      class="tk-music-icon tk-icon-playing"
    >
      🎵
    </span>
    <span
      v-else
      class="tk-music-icon tk-icon-paused"
    >
      ▶
    </span>
  </button>
</template>

<style scoped>
.tk-music-toggle {
  position: fixed;
  bottom: 1.5rem;
  right: 1.5rem;
  width: 48px;
  height: 48px;
  min-width: 44px;
  min-height: 44px;
  border-radius: 50%;
  background-color: var(--tk-color-surface, #ffffff);
  color: var(--tk-color-primary, #333333);
  border: 1px solid rgba(0, 0, 0, 0.1);
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.15);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  z-index: 999;
  transition: transform 0.2s ease, box-shadow 0.2s ease;
  padding: 0;
}

.tk-music-toggle:hover {
  transform: scale(1.08);
  box-shadow: 0 6px 20px rgba(0, 0, 0, 0.2);
}

.tk-music-toggle:focus-visible {
  outline: 2px solid var(--tk-color-primary);
  outline-offset: 2px;
}

.tk-music-icon {
  font-size: 1.25rem;
  line-height: 1;
}

.tk-icon-playing {
  animation: tk-spin 4s linear infinite;
}

@keyframes tk-spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .tk-icon-playing {
    animation: none;
  }
}
</style>
