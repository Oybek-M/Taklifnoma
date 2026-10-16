import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { describe, expect, it } from 'vitest'
import { createSSRApp, h } from 'vue'
import { renderToString } from 'vue/server-renderer'
import InvitationRenderer from '../src/render/InvitationRenderer.vue'
import { SAMPLE_NAHOR } from '../src/samples/nahor.js'
import type { InvitationDocument, Locale } from '../src/schema/index.js'

const __dirname = path.dirname(fileURLToPath(import.meta.url))
const golden = JSON.parse(
  fs.readFileSync(path.join(__dirname, 'golden/v1-full.json'), 'utf-8'),
) as InvitationDocument

const LOCALES: Locale[] = ['uz-Latn', 'uz-Cyrl', 'ru', 'en']

describe('SSR smoke test', () => {
  for (const locale of LOCALES) {
    it(`renders golden document in locale ${locale} without errors`, async () => {
      const app = createSSRApp({
        render: () =>
          h(InvitationRenderer, {
            doc: golden,
            locale,
            mode: 'public',
            guestName: 'Valijon',
            now: Date.parse('2026-10-15T12:00:00Z'),
          }),
      })

      const html = await renderToString(app)
      expect(html).toContain('tk-root')
      expect(html).toContain('Valijon')
      // No raw binding pattern {something} should remain in the rendered output
      expect(html).not.toMatch(/\{[a-zA-Z0-9_.-]+\}/)
    })

    it(`renders SAMPLE_NAHOR in locale ${locale} without errors`, async () => {
      const app = createSSRApp({
        render: () =>
          h(InvitationRenderer, {
            doc: SAMPLE_NAHOR,
            locale,
            mode: 'public',
            guestName: 'Nodirbek',
            now: Date.parse('2026-10-15T12:00:00Z'),
          }),
      })

      const html = await renderToString(app)
      expect(html).toContain('tk-root')
      expect(html).toContain('Nodirbek')
      expect(html).not.toMatch(/\{[a-zA-Z0-9_.-]+\}/)
    })
  }

  it('hidden section is absent in public mode but present in editor mode', async () => {
    const docWithHidden: InvitationDocument = {
      ...SAMPLE_NAHOR,
      sections: SAMPLE_NAHOR.sections.map((s, idx) =>
        idx === 1 ? { ...s, visible: false } : s,
      ),
    }

    // Public mode
    const publicApp = createSSRApp({
      render: () =>
        h(InvitationRenderer, {
          doc: docWithHidden,
          locale: 'uz-Latn',
          mode: 'public',
        }),
    })
    const publicHtml = await renderToString(publicApp)
    expect(publicHtml).not.toContain('id="section-s2"')

    // Editor mode
    const editorApp = createSSRApp({
      render: () =>
        h(InvitationRenderer, {
          doc: docWithHidden,
          locale: 'uz-Latn',
          mode: 'editor',
        }),
    })
    const editorHtml = await renderToString(editorApp)
    expect(editorHtml).toContain('id="section-s2"')
    expect(editorHtml).toContain('tk-hidden')
  })
})
