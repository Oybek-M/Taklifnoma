// @vitest-environment happy-dom
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import { nextTick } from 'vue'
import SectionRsvp from '../src/sections/rsvp/SectionRsvp.vue'
import { RENDERER_CONTEXT_KEY, type RendererContext } from '../src/render/types.js'
import { getUiStrings } from '../src/render/ui-strings.js'
import { SAMPLE_NAHOR } from '../src/samples/nahor.js'
import { ServiceError, type InvitationServices } from '../src/render/services.js'
import type { RsvpSection } from '../src/schema/index.js'

describe('SectionRsvp component', () => {
  const defaultSection: RsvpSection = {
    id: 's-rsvp',
    type: 'rsvp',
    variant: 'form',
    visible: true,
    props: {
      title: {
        'uz-Latn': 'Tashrifingizni tasdiqlang',
        'uz-Cyrl': 'Ташрифингизни тасдиқланг',
        'ru': 'Подтвердите присутствие',
        'en': 'RSVP',
      },
    },
  }

  function createMockServices(overrides: Partial<InvitationServices> = {}): InvitationServices {
    return {
      submitRsvp: vi.fn().mockResolvedValue({ id: 'rsvp-123', editToken: 'token-abc' }),
      updateRsvp: vi.fn().mockResolvedValue(undefined),
      submitWish: vi.fn().mockResolvedValue({ id: 'wish-123', status: 'Approved' }),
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
    localStorage.clear()
    vi.clearAllMocks()
  })

  it('validation: an empty name blocks submit and shows error', async () => {
    const services = createMockServices()
    const ctx = createRendererContext({ services, guestName: '' })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    const nameInput = wrapper.find<HTMLInputElement>('#rsvp-name')
    expect(nameInput.element.value).toBe('')

    // Trigger submit
    await wrapper.find('form').trigger('submit.prevent')
    await nextTick()

    // Service should not be called
    expect(services.submitRsvp).not.toHaveBeenCalled()

    // Alert error should be rendered
    const alert = wrapper.find('[role="alert"]')
    expect(alert.exists()).toBe(true)
    expect(alert.text()).toContain(ctx.ui.errorRequiredName)
  })

  it('party stepper respects max and min limits', async () => {
    const ctx = createRendererContext({
      doc: {
        ...SAMPLE_NAHOR,
        event: {
          ...SAMPLE_NAHOR.event,
          rsvp: {
            ...SAMPLE_NAHOR.event.rsvp,
            maxParty: 3,
          },
        },
      },
    })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    const decrementBtn = wrapper.find('.tk-stepper-btn[aria-label="Kamaytirish"]')
    const incrementBtn = wrapper.find('.tk-stepper-btn[aria-label="Koʻpaytirish"]')
    const stepperVal = wrapper.find('.tk-stepper-val')

    // Initial value is 1, so decrement is disabled
    expect(stepperVal.text()).toBe('1')
    expect(decrementBtn.attributes('disabled')).toBeDefined()
    expect(incrementBtn.attributes('disabled')).toBeUndefined()

    // Increment to 2
    await incrementBtn.trigger('click')
    expect(stepperVal.text()).toBe('2')
    expect(decrementBtn.attributes('disabled')).toBeUndefined()
    expect(incrementBtn.attributes('disabled')).toBeUndefined()

    // Increment to 3 (maxParty)
    await incrementBtn.trigger('click')
    expect(stepperVal.text()).toBe('3')
    expect(incrementBtn.attributes('disabled')).toBeDefined()

    // Cannot increment further
    await incrementBtn.trigger('click')
    expect(stepperVal.text()).toBe('3')

    // Decrement back to 1
    await decrementBtn.trigger('click')
    expect(stepperVal.text()).toBe('2')
    await decrementBtn.trigger('click')
    expect(stepperVal.text()).toBe('1')
    expect(decrementBtn.attributes('disabled')).toBeDefined()
  })

  it('attending "no" hides party size stepper', async () => {
    const ctx = createRendererContext()

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    // Initially attending is "yes", stepper is present
    expect(wrapper.find('#rsvp-party-stepper').exists()).toBe(true)

    // Select "no"
    const noRadio = wrapper.find('input[type="radio"][value="no"]')
    await noRadio.setValue(true)
    await nextTick()

    // Stepper should be hidden
    expect(wrapper.find('#rsvp-party-stepper').exists()).toBe(false)

    // Switch back to "maybe" or "yes"
    const maybeRadio = wrapper.find('input[type="radio"][value="maybe"]')
    await maybeRadio.setValue(true)
    await nextTick()

    expect(wrapper.find('#rsvp-party-stepper').exists()).toBe(true)
  })

  it('deadline expired (now > deadline) shows closed state', async () => {
    // End of day Tashkent is 2026-10-20T23:59:59.999+05:00
    const nowAfter = Date.parse('2026-10-21T00:00:01+05:00')
    const ctx = createRendererContext({
      now: nowAfter,
      doc: {
        ...SAMPLE_NAHOR,
        event: {
          ...SAMPLE_NAHOR.event,
          rsvp: {
            ...SAMPLE_NAHOR.event.rsvp,
            deadline: '2026-10-20',
          },
        },
      },
    })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })
    await nextTick()

    // Form should not be rendered
    expect(wrapper.find('.tk-rsvp-form').exists()).toBe(false)

    // Closed card should be visible
    const closedCard = wrapper.find('.tk-rsvp-closed-card')
    expect(closedCard.exists()).toBe(true)
    expect(closedCard.text()).toContain(ctx.ui.rsvpClosedTitle)
    expect(closedCard.text()).toContain(ctx.ui.rsvpClosedText)
  })

  it('submit calls submitRsvp once and stores record in localStorage', async () => {
    const services = createMockServices()
    const ctx = createRendererContext({ services, guestName: 'Ali Valiyev' })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    // Submit form
    await wrapper.find('form').trigger('submit.prevent')
    await nextTick()

    expect(services.submitRsvp).toHaveBeenCalledTimes(1)
    expect(services.submitRsvp).toHaveBeenCalledWith(
      expect.objectContaining({
        name: 'Ali Valiyev',
        attending: 'yes',
        partySize: 1,
      }),
    )

    // Check localStorage
    const saved = localStorage.getItem('tk:rsvp:test-wedding')
    expect(saved).not.toBeNull()
    const parsed = JSON.parse(saved!)
    expect(parsed.id).toBe('rsvp-123')
    expect(parsed.editToken).toBe('token-abc')
    expect(parsed.answer.name).toBe('Ali Valiyev')

    // Shows thank-you state
    expect(wrapper.find('.tk-rsvp-submitted-card').exists()).toBe(true)
    expect(wrapper.find('.tk-rsvp-submitted-title').text()).toContain(ctx.ui.rsvpSubmittedTitle)
    expect(wrapper.find('.tk-rsvp-summary-val').text()).toContain('Ali Valiyev')
  })

  it('initial mount with stored record shows thank-you state', async () => {
    const stored = {
      id: 'existing-1',
      editToken: 'tok-existing',
      answer: {
        name: 'Zuhraxon',
        attending: 'maybe',
        partySize: 2,
      },
    }
    localStorage.setItem('tk:rsvp:test-wedding', JSON.stringify(stored))

    const services = createMockServices()
    const ctx = createRendererContext({ services })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    await nextTick()

    // Form should not be shown
    expect(wrapper.find('.tk-rsvp-form').exists()).toBe(false)

    // Thank-you state shown with stored details
    const submittedCard = wrapper.find('.tk-rsvp-submitted-card')
    expect(submittedCard.exists()).toBe(true)
    expect(submittedCard.text()).toContain('Zuhraxon')
    expect(submittedCard.text()).toContain(ctx.ui.rsvpMaybe)
  })

  it('"Javobni oʻzgartirish" reopens form and submit calls updateRsvp', async () => {
    const stored = {
      id: 'existing-1',
      editToken: 'tok-existing',
      answer: {
        name: 'Zuhraxon',
        attending: 'yes',
        partySize: 1,
      },
    }
    localStorage.setItem('tk:rsvp:test-wedding', JSON.stringify(stored))

    const services = createMockServices()
    const ctx = createRendererContext({ services })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })
    await nextTick()

    // Click "Javobni oʻzgartirish"
    const changeBtn = wrapper.find('.tk-btn-change')
    expect(changeBtn.exists()).toBe(true)
    await changeBtn.trigger('click')
    await nextTick()

    // Form should be reopened and prefilled
    expect(wrapper.find('.tk-rsvp-form').exists()).toBe(true)
    const nameInput = wrapper.find<HTMLInputElement>('#rsvp-name')
    expect(nameInput.element.value).toBe('Zuhraxon')

    // Change name and submit
    await nameInput.setValue('Zuhraxon Karimova')
    await wrapper.find('form').trigger('submit.prevent')
    await nextTick()

    // Should call updateRsvp, NOT submitRsvp
    expect(services.submitRsvp).not.toHaveBeenCalled()
    expect(services.updateRsvp).toHaveBeenCalledTimes(1)
    expect(services.updateRsvp).toHaveBeenCalledWith(
      'existing-1',
      'tok-existing',
      expect.objectContaining({
        name: 'Zuhraxon Karimova',
      }),
    )

    // Should return to thank-you state
    expect(wrapper.find('.tk-rsvp-submitted-card').exists()).toBe(true)
  })

  it('each ServiceError displays its localized message', async () => {
    const testCases = [
      {
        err: new ServiceError('Closed', 410, 'RSVP_CLOSED'),
        expectedText: 'Javob berish muddati tugagan',
      },
      {
        err: new ServiceError('Too large', 422, 'RSVP_PARTY_TOO_LARGE'),
        expectedText: 'Mehmonlar soni ruxsat etilgan limitdan koʻp',
      },
      {
        err: new ServiceError('Rate limited', 429),
        expectedText: 'Iltimos, biroz kutib qayta urinib koʻring',
      },
      {
        err: new ServiceError('Network failure', 0, 'NETWORK_ERROR'),
        expectedText: 'Tarmoqda xatolik yuz berdi. Qayta urinib koʻring',
      },
    ]

    for (const tc of testCases) {
      const services = createMockServices({
        submitRsvp: vi.fn().mockRejectedValue(tc.err),
      })
      const ctx = createRendererContext({ services, guestName: 'Test Mehmon' })

      const wrapper = mount(SectionRsvp, {
        props: { section: defaultSection },
        global: {
          provide: {
            [RENDERER_CONTEXT_KEY as symbol]: ctx,
          },
        },
      })

      await wrapper.find('form').trigger('submit.prevent')
      await nextTick()

      const alert = wrapper.find('[role="alert"]')
      expect(alert.exists()).toBe(true)
      expect(alert.text()).toContain(tc.expectedText)
    }
  })

  it('with missing services, preview mode notice is displayed without calling anything', async () => {
    const ctx = createRendererContext({ services: undefined, guestName: 'Sinovchi' })

    const wrapper = mount(SectionRsvp, {
      props: { section: defaultSection },
      global: {
        provide: {
          [RENDERER_CONTEXT_KEY as symbol]: ctx,
        },
      },
    })

    await wrapper.find('form').trigger('submit.prevent')
    await nextTick()

    const alert = wrapper.find('[role="alert"]')
    expect(alert.exists()).toBe(true)
    expect(alert.text()).toContain(ctx.ui.previewModeNotice)
    expect(localStorage.getItem('tk:rsvp:test-wedding')).toBeNull()
  })
})
