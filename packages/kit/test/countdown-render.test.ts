import { describe, expect, it } from 'vitest'
import { createSSRApp, h } from 'vue'
import { renderToString } from 'vue/server-renderer'
import InvitationRenderer from '../src/render/InvitationRenderer.vue'
import { SAMPLE_NAHOR } from '../src/samples/nahor.js'

describe('countdown render', () => {
  it('renders exact countdown values with a fixed now', async () => {
    // Event is on 2026-10-24T07:00:00+05:00
    // Fix now exactly 3 days, 2 hours, 15 minutes before
    // 2026-10-21T04:45:00+05:00
    const fixedNow = Date.parse('2026-10-21T04:45:00+05:00')

    const app = createSSRApp({
      render: () =>
        h(InvitationRenderer, {
          doc: SAMPLE_NAHOR,
          locale: 'uz-Latn',
          mode: 'public',
          now: fixedNow,
        }),
    })

    const html = await renderToString(app)
    expect(html).toContain('tk-countdown')
    expect(html).toContain('03') // 3 days
    expect(html).toContain('02') // 2 hours
    expect(html).toContain('15') // 15 mins
    expect(html).toContain('kun')
    expect(html).toContain('soat')
  })

  it('renders done message when event is in the past', async () => {
    const pastNow = Date.parse('2026-10-25T10:00:00+05:00')

    const app = createSSRApp({
      render: () =>
        h(InvitationRenderer, {
          doc: SAMPLE_NAHOR,
          locale: 'uz-Latn',
          mode: 'public',
          now: pastNow,
        }),
    })

    const html = await renderToString(app)
    expect(html).toContain('Marosim boshlandi')
  })
})
