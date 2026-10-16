import { onMounted, onUnmounted, ref, type Ref } from 'vue'
import type { AudioState } from '../types.js'

export function useInvitationAudio(musicSrc?: string): {
  audioRef: Ref<HTMLAudioElement | null>
  audioState: AudioState
} {
  const audioRef = ref<HTMLAudioElement | null>(null)
  const isPlaying = ref(false)
  const isAvailable = ref(Boolean(musicSrc))

  async function play(): Promise<void> {
    if (!audioRef.value || !musicSrc) {
      return
    }
    try {
      await audioRef.value.play()
      isPlaying.value = true
    }
    catch (e) {
      isPlaying.value = false
      // Autoplay rejection is expected in some browsers without user interaction
      console.warn('Audio playback was prevented by the browser:', e)
    }
  }

  function pause(): void {
    if (audioRef.value) {
      audioRef.value.pause()
      isPlaying.value = false
    }
  }

  function toggle(): void {
    if (isPlaying.value) {
      pause()
    }
    else {
      void play()
    }
  }

  function handleVisibilityChange() {
    if (typeof document !== 'undefined' && document.hidden) {
      if (isPlaying.value) {
        pause()
      }
    }
  }

  onMounted(() => {
    if (typeof document !== 'undefined') {
      document.addEventListener('visibilitychange', handleVisibilityChange)
    }
  })

  onUnmounted(() => {
    if (typeof document !== 'undefined') {
      document.removeEventListener('visibilitychange', handleVisibilityChange)
    }
    if (audioRef.value) {
      audioRef.value.pause()
    }
  })

  return {
    audioRef,
    audioState: {
      isPlaying,
      isAvailable,
      play,
      pause,
      toggle,
    },
  }
}
