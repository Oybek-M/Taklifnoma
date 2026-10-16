// @vitest-environment happy-dom
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import { nextTick } from 'vue'
import SectionWishes from '../src/sections/wishes/SectionWishes.vue'
import { RENDERER_CONTEXT_KEY, type RendererContext } from '../src/render/types.js'
import { getUiStrings } from '../src/render/ui-strings.js'
import { SAMPLE_NAHOR } from '../src/samples/nahor.js'
import type { InvitationServices, WishItem } from '../src/render/services.js'
import type { WishesSection } from '../src/schema/index.js'

describe('SectionWishes component', () => {
  const defaultSection: WishesSection = {
    id: 's-wishes',
    type: 'wishes',
    variant: 'wall',
    visible: true,
    props: {
      title: {
        'uz-Latn': 'Ezgu tilaklar',
        'uz-Cyrl': 'Эзгу тилаклар',
        'ru': 'Пожелания',
        'en': 'Wishes',
      },
      moderation: 'post',
      allowPrivate: true,
    },
  }

  function createMockServices(overrides: Partial<InvitationServices> = {}): InvitationServices {
    return {
      submitRsvp: vi.fn().mockResolvedValue({ id: 'rsvp-1', editToken: 'tok-1' }),
      updateRsvp: vi.fn().mockResolvedValue(undefined),
      submitWish: vi.fn().mockResolvedValue({ id: 'wish-1', status: 'Approved' }),
      listWishes: vi.fn().mockResolvedValue({ items: [], nextCursor: undefined }),
      ...overrides,
    }
  }

  function createRendererContext(overrides: Partial<RendererContext> = {}): RendererContext {
    const locale = overrides.locale ?? 'uz-Latn'
    return {
      doc: SAMPLE_NAHOR,
      locale,
      mode: 'public',
      slug: 'test-wedding',
      guestName: '',
      assetUrl: (id: string) => id,
      now: Date.parse('2026-10-15T12:00:00+05:00'),
      ui: getUiStrings(locale),
      resolve: (text) => {
        if (!text) return ''
        if (typeof text === 'string') return text
        return text[locale] ?? ''
      },
      ...overrides,
    }
  }

  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('Pending vs Approved behaviour on submit', async () => {
    // 1. Pending behaviour
    const pendingServices = createMockServices({
      submitWish: vi.fn().mockResolvedValue({ id: 'wish-p', status: 'Pending' }),
      listWishes: vi.fn().mockResolvedValue({ items: [], nextCursor: undefined }),
    })
    const pendingCtx = createRendererContext({ services: pendingServices })

    const wrapperPending = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: pendingCtx,
        },
      },
    })
    await nextTick()

    // Fill form and submit
    await wrapperPending.find('#wishes-name').setValue('Botir')
    await wrapperPending.find('#wishes-message').setValue('Baxtli boʻlinglar!')
    await wrapperPending.find('form').trigger('submit.prevent')
    await nextTick()

    expect(pendingServices.submitWish).toHaveBeenCalledTimes(1)
    expect(pendingServices.submitWish).toHaveBeenCalledWith({
      name: 'Botir',
      message: 'Baxtli boʻlinglar!',
      isPrivate: undefined,
      website: undefined,
    })

    // Status message shown
    const successAlert = wrapperPending.find('.tk-wishes-alert.is-success')
    expect(successAlert.exists()).toBe(true)
    expect(successAlert.text()).toContain(pendingCtx.ui.wishesPendingNote)

    // Wish is NOT in the public items list
    expect(wrapperPending.findAll('.tk-wish-card')).toHaveLength(0)

    // 2. Approved behaviour
    const approvedServices = createMockServices({
      submitWish: vi.fn().mockResolvedValue({ id: 'wish-a', status: 'Approved' }),
      listWishes: vi.fn().mockResolvedValue({ items: [], nextCursor: undefined }),
    })
    const approvedCtx = createRendererContext({ services: approvedServices })

    const wrapperApproved = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: approvedCtx,
        },
      },
    })
    await nextTick()

    await wrapperApproved.find('#wishes-name').setValue('Dilshod')
    await wrapperApproved.find('#wishes-message').setValue('Qoʻsha qaringlar!')
    await wrapperApproved.find('form').trigger('submit.prevent')
    await nextTick()

    expect(approvedServices.submitWish).toHaveBeenCalledTimes(1)

    // Wish is optimistically added to the list
    const cards = wrapperApproved.findAll('.tk-wish-card')
    expect(cards).toHaveLength(1)
    expect(cards[0].find('.tk-wish-author').text()).toBe('Dilshod')
    expect(cards[0].find('.tk-wish-message').text()).toBe('Qoʻsha qaringlar!')
  })

  it('paging appends without duplicates and hides button when nextCursor is absent', async () => {
    const page1: WishItem[] = [
      { id: 'w-1', name: 'Nodira', message: 'Tabriklayman!', createdAt: '2026-10-15T10:00:00Z' },
    ]
    const page2: WishItem[] = [
      // w-1 is duplicated in response, w-2 is new
      { id: 'w-1', name: 'Nodira', message: 'Tabriklayman!', createdAt: '2026-10-15T10:00:00Z' },
      { id: 'w-2', name: 'Zafar', message: 'Omad yor boʻlsin!', createdAt: '2026-10-15T09:00:00Z' },
    ]

    const listWishesMock = vi.fn()
      .mockResolvedValueOnce({ items: page1, nextCursor: 'cur-page-2' })
      .mockResolvedValueOnce({ items: page2, nextCursor: undefined })

    const services = createMockServices({ listWishes: listWishesMock })
    const ctx = createRendererContext({ services })

    const wrapper = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    // Wait for initial onMounted load
    await nextTick()
    await new Promise(resolve => setTimeout(resolve, 0))
    await nextTick()

    expect(listWishesMock).toHaveBeenCalledTimes(1)
    expect(wrapper.findAll('.tk-wish-card')).toHaveLength(1)

    // Load more button should exist with nextCursor
    const loadMoreBtn = wrapper.find('.tk-wishes-load-more')
    expect(loadMoreBtn.exists()).toBe(true)
    expect(loadMoreBtn.text()).toContain(ctx.ui.wishesLoadMore)

    // Click load more
    await loadMoreBtn.trigger('click')
    await nextTick()
    await new Promise(resolve => setTimeout(resolve, 0))
    await nextTick()

    expect(listWishesMock).toHaveBeenCalledTimes(2)
    expect(listWishesMock).toHaveBeenLastCalledWith('cur-page-2')

    // Appended without duplicates: exactly 2 cards, not 3
    const allCards = wrapper.findAll('.tk-wish-card')
    expect(allCards).toHaveLength(2)
    expect(allCards[0].text()).toContain('Nodira')
    expect(allCards[1].text()).toContain('Zafar')

    // Next cursor is undefined now, so load more button should be gone
    expect(wrapper.find('.tk-wishes-load-more').exists()).toBe(false)
  })

  it('isPrivate is hidden when allowPrivate is false, and shown when true', async () => {
    const ctx = createRendererContext()

    // 1. allowPrivate: false
    const sectionDisallowed: WishesSection = {
      ...defaultSection,
      props: {
        ...defaultSection.props,
        allowPrivate: false,
      },
    }

    const wrapperDisallowed = mount(SectionWishes, {
      props: { section: sectionDisallowed },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })
    expect(wrapperDisallowed.find('.tk-wishes-checkbox-label').exists()).toBe(false)

    // 2. allowPrivate: true
    const wrapperAllowed = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })
    expect(wrapperAllowed.find('.tk-wishes-checkbox-label').exists()).toBe(true)
    expect(wrapperAllowed.find('.tk-wishes-checkbox-label').text()).toContain(ctx.ui.wishesPrivate)
  })

  it('the text is escaped (<img onerror> stays literal string, no execution)', async () => {
    const maliciousPayload = '<img src="invalid" onerror="alert(1)"> & <script>alert(2)</script>'
    const items: WishItem[] = [
      {
        id: 'w-xss',
        name: 'Hacker',
        message: maliciousPayload,
        createdAt: '2026-10-15T12:00:00Z',
      },
    ]

    const services = createMockServices({
      listWishes: vi.fn().mockResolvedValue({ items, nextCursor: undefined }),
    })
    const ctx = createRendererContext({ services })

    const wrapper = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    await nextTick()
    await new Promise(resolve => setTimeout(resolve, 0))
    await nextTick()

    // No <img> tag should exist inside the message container
    const messageEl = wrapper.find('.tk-wish-message')
    expect(messageEl.find('img').exists()).toBe(false)
    expect(messageEl.find('script').exists()).toBe(false)

    // The text content is literal string
    expect(messageEl.text()).toBe(maliciousPayload)
  })

  it('with missing services, preview mode notice is displayed on submit', async () => {
    const ctx = createRendererContext({ services: undefined })

    const wrapper = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    await wrapper.find('#wishes-name').setValue('Mehmon')
    await wrapper.find('#wishes-message').setValue('Ezgulik tilayman')
    await wrapper.find('form').trigger('submit.prevent')
    await nextTick()

    const alert = wrapper.find('.tk-wishes-alert.is-error')
    expect(alert.exists()).toBe(true)
    expect(alert.text()).toContain(ctx.ui.previewModeNotice)
  })

  it('empty state is displayed when wishes list is empty', async () => {
    const services = createMockServices({
      listWishes: vi.fn().mockResolvedValue({ items: [], nextCursor: undefined }),
    })
    const ctx = createRendererContext({ services })

    const wrapper = mount(SectionWishes, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    await nextTick()
    await new Promise(resolve => setTimeout(resolve, 0))
    await nextTick()

    const empty = wrapper.find('.tk-wishes-empty')
    expect(empty.exists()).toBe(true)
    expect(empty.text()).toContain(ctx.ui.wishesEmpty)
  })
})
