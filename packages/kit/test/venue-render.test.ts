import { describe, expect, it } from 'vitest'
import { createSSRApp, h } from 'vue'
import { renderToString } from 'vue/server-renderer'
import InvitationRenderer from '../src/render/InvitationRenderer.vue'
import { SAMPLE_NAHOR } from '../src/samples/nahor.js'
import type { InvitationDocument } from '../src/schema/index.js'

describe('venue map buttons render', () => {
  it('renders only the existing map links', async () => {
    // Modify SAMPLE_NAHOR to only have Yandex link and no geo coordinates
    const docOnlyYandex: InvitationDocument = {
      ...SAMPLE_NAHOR,
      event: {
        ...SAMPLE_NAHOR.event,
        parts: [
          {
            ...SAMPLE_NAHOR.event.parts[0]!,
            venue: {
              ...SAMPLE_NAHOR.event.parts[0]!.venue,
              geo: undefined,
              links: {
                yandex: 'https://yandex.uz/maps/custom-link',
              },
            },
          },
        ],
      },
    }

    const app = createSSRApp({
      render: () =>
        h(InvitationRenderer, {
          doc: docOnlyYandex,
          locale: 'uz-Latn',
          mode: 'public',
        }),
    })

    const html = await renderToString(app)
    expect(html).toContain('tk-btn-yandex')
    expect(html).toContain('https://yandex.uz/maps/custom-link')
    expect(html).not.toContain('tk-btn-google')
    expect(html).not.toContain('tk-btn-2gis')
  })
})
