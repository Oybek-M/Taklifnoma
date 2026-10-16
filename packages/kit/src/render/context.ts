import { inject } from 'vue'
import { RENDERER_CONTEXT_KEY, type RendererContext } from './types.js'

export function useRendererContext(): RendererContext {
  const ctx = inject(RENDERER_CONTEXT_KEY)
  if (!ctx) {
    throw new Error('useRendererContext must be used within an InvitationRenderer')
  }
  return ctx
}
