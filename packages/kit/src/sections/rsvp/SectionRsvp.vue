<script setup lang="ts">
import type { RsvpInput, ServiceError } from '../../render/services.js'
import type { RsvpSection } from '../../schema/index.js'
import { computed, onMounted, ref } from 'vue'
import { formatDeadline } from '../../datetime/format.js'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: RsvpSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const storageKey = computed(() => `tk:rsvp:${ctx.slug || 'default'}`)

interface StoredRsvp {
  id: string
  editToken: string
  answer: RsvpInput
}

const storedRecord = ref<StoredRsvp | null>(null)
const isEditing = ref(false)
const isSubmitting = ref(false)
const errorMessage = ref<string | null>(null)

// Form fields
const name = ref(ctx.guestName || '')
const attending = ref<'yes' | 'no' | 'maybe'>('yes')
const partySize = ref(1)
const selectedParts = ref<string[]>([])
const phone = ref('')
const note = ref('')
const website = ref('')

const rsvpConfig = computed(() => ctx.doc.event?.rsvp)

const maxParty = computed(() => {
  const ctxAudience = (ctx as unknown as { audience?: { maxParty?: number } }).audience
  const sectionProps = props.section.props as unknown as { maxParty?: number }
  return ctxAudience?.maxParty ?? sectionProps.maxParty ?? rsvpConfig.value?.maxParty ?? 10
})

const visibleParts = computed(() => ctx.doc.event?.parts ?? [])

// Initialize parts selection to all parts
if (visibleParts.value.length > 0) {
  selectedParts.value = visibleParts.value.map(p => p.id)
}

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title)
  }
  return ''
})

const resolvedNote = computed(() => {
  if (props.section.props.note) {
    return ctx.resolve(props.section.props.note)
  }
  return ''
})

const deadlineStr = computed(() => rsvpConfig.value?.deadline)

const deadlineFormatted = computed(() => {
  if (!deadlineStr.value) return ''
  return formatDeadline(deadlineStr.value, ctx.locale)
})

const isClosed = computed(() => {
  if (!deadlineStr.value) return false
  const nowMs = ctx.now ?? Date.now()
  const dateOnly = deadlineStr.value.split('T')[0]
  const endOfDayMs = Date.parse(`${dateOnly}T23:59:59.999+05:00`)
  return nowMs > endOfDayMs
})

onMounted(() => {
  try {
    const raw = localStorage.getItem(storageKey.value)
    if (raw) {
      const parsed = JSON.parse(raw) as StoredRsvp
      if (parsed && typeof parsed === 'object' && parsed.id && parsed.editToken) {
        storedRecord.value = parsed
      }
    }
  }
  catch {
    // Ignore localStorage read errors in SSR or restricted environments
  }
})

function startEditing() {
  if (storedRecord.value) {
    const a = storedRecord.value.answer
    name.value = a.name
    attending.value = a.attending
    partySize.value = a.partySize
    if (a.parts) {
      selectedParts.value = [...a.parts]
    }
    phone.value = a.phone || ''
    note.value = a.note || ''
  }
  isEditing.value = true
  errorMessage.value = null
}

function handleDecrementParty() {
  if (partySize.value > 1) {
    partySize.value--
  }
}

function handleIncrementParty() {
  if (partySize.value < maxParty.value) {
    partySize.value++
  }
}

function mapServiceError(err: unknown): string {
  if (err && typeof err === 'object' && 'status' in err) {
    const se = err as ServiceError
    if (se.code === 'RSVP_CLOSED' || se.status === 410) {
      return ctx.ui.errorRsvpClosed
    }
    if (se.code === 'RSVP_PARTY_TOO_LARGE' || se.status === 422) {
      return ctx.ui.errorRsvpPartyTooLarge
    }
    if (se.status === 429) {
      return ctx.ui.errorRateLimit
    }
    if (se.code === 'NETWORK_ERROR' || se.status === 0) {
      return ctx.ui.errorNetwork
    }
    if (se.message) {
      return se.message
    }
  }
  return ctx.ui.errorNetwork
}

async function handleSubmit() {
  if (isSubmitting.value) return

  errorMessage.value = null

  const trimmedName = name.value.trim()
  if (!trimmedName) {
    errorMessage.value = ctx.ui.errorRequiredName
    return
  }

  // Preview mode check: if services is missing or submitRsvp is not provided
  if (!ctx.services || !ctx.services.submitRsvp) {
    errorMessage.value = ctx.ui.previewModeNotice
    return
  }

  const payload: RsvpInput = {
    name: trimmedName,
    attending: attending.value,
    partySize: attending.value === 'no' ? 1 : partySize.value,
    parts: visibleParts.value.length > 1 ? selectedParts.value : undefined,
    phone: rsvpConfig.value?.askPhone && phone.value.trim() ? phone.value.trim() : undefined,
    note: note.value.trim() || undefined,
    website: website.value.trim() || undefined,
  }

  isSubmitting.value = true

  try {
    if (storedRecord.value && isEditing.value) {
      await ctx.services.updateRsvp(storedRecord.value.id, storedRecord.value.editToken, payload)
      const updated: StoredRsvp = {
        id: storedRecord.value.id,
        editToken: storedRecord.value.editToken,
        answer: payload,
      }
      storedRecord.value = updated
      try {
        localStorage.setItem(storageKey.value, JSON.stringify(updated))
      }
      catch {
        // Ignore localStorage quota errors
      }
      isEditing.value = false
    }
    else {
      const res = await ctx.services.submitRsvp(payload)
      const created: StoredRsvp = {
        id: res.id,
        editToken: res.editToken,
        answer: payload,
      }
      storedRecord.value = created
      try {
        localStorage.setItem(storageKey.value, JSON.stringify(created))
      }
      catch {
        // Ignore localStorage quota errors
      }
      isEditing.value = false
    }
  }
  catch (err) {
    errorMessage.value = mapServiceError(err)
  }
  finally {
    isSubmitting.value = false
  }
}
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div class="tk-rsvp">
      <!-- Title & Note Header -->
      <div class="tk-rsvp-header">
        <h2 class="tk-rsvp-title">
          {{ resolvedTitle || ctx.ui.rsvpAttendingLabel }}
        </h2>
        <p
          v-if="resolvedNote"
          class="tk-rsvp-note"
        >
          {{ resolvedNote }}
        </p>
        <p
          v-if="deadlineFormatted && !isClosed && (!storedRecord || isEditing)"
          class="tk-rsvp-deadline"
        >
          {{ deadlineFormatted }}
        </p>
      </div>

      <!-- Closed State -->
      <div
        v-if="isClosed && (!storedRecord || isEditing)"
        class="tk-rsvp-closed-card"
      >
        <h3 class="tk-rsvp-closed-title">
          {{ ctx.ui.rsvpClosedTitle }}
        </h3>
        <p class="tk-rsvp-closed-text">
          {{ ctx.ui.rsvpClosedText }}
        </p>
      </div>

      <!-- Thank You / Submitted State -->
      <div
        v-else-if="storedRecord && !isEditing"
        class="tk-rsvp-submitted-card"
      >
        <h3 class="tk-rsvp-submitted-title">
          {{ ctx.ui.rsvpSubmittedTitle }}
        </h3>
        <p class="tk-rsvp-submitted-text">
          {{ ctx.ui.rsvpSubmittedText }}
        </p>

        <div class="tk-rsvp-summary">
          <div class="tk-rsvp-summary-item">
            <span class="tk-rsvp-summary-label">{{ ctx.ui.rsvpName }}:</span>
            <span class="tk-rsvp-summary-val">{{ storedRecord.answer.name }}</span>
          </div>
          <div class="tk-rsvp-summary-item">
            <span class="tk-rsvp-summary-label">{{ ctx.ui.rsvpAttendingLabel }}:</span>
            <span
              class="tk-rsvp-summary-badge"
              :class="`is-${storedRecord.answer.attending}`"
            >
              {{
                storedRecord.answer.attending === 'yes'
                  ? ctx.ui.rsvpYes
                  : storedRecord.answer.attending === 'maybe'
                    ? ctx.ui.rsvpMaybe
                    : ctx.ui.rsvpNo
              }}
            </span>
          </div>
          <div
            v-if="storedRecord.answer.attending !== 'no'"
            class="tk-rsvp-summary-item"
          >
            <span class="tk-rsvp-summary-label">{{ ctx.ui.rsvpPartySize }}:</span>
            <span class="tk-rsvp-summary-val">{{ storedRecord.answer.partySize }}</span>
          </div>
        </div>

        <button
          v-if="!isClosed"
          type="button"
          class="tk-btn tk-btn-change"
          @click="startEditing"
        >
          {{ ctx.ui.rsvpChangeAnswer }}
        </button>
      </div>

      <!-- Normal RSVP Form -->
      <form
        v-else
        class="tk-rsvp-form"
        @submit.prevent="handleSubmit"
      >
        <!-- Error Alert -->
        <div
          v-if="errorMessage"
          class="tk-rsvp-alert"
          role="alert"
          aria-live="assertive"
        >
          {{ errorMessage }}
        </div>

        <!-- Attending Options -->
        <fieldset class="tk-rsvp-fieldset">
          <legend class="tk-visually-hidden">
            {{ ctx.ui.rsvpAttendingLabel }}
          </legend>
          <div class="tk-rsvp-attending-grid">
            <label
              class="tk-rsvp-radio-card"
              :class="{ 'is-selected': attending === 'yes' }"
            >
              <input
                v-model="attending"
                type="radio"
                value="yes"
                name="attending"
                class="tk-visually-hidden"
              >
              <span class="tk-radio-indicator">✓</span>
              <span class="tk-radio-text">{{ ctx.ui.rsvpYes }}</span>
            </label>

            <label
              class="tk-rsvp-radio-card"
              :class="{ 'is-selected': attending === 'maybe' }"
            >
              <input
                v-model="attending"
                type="radio"
                value="maybe"
                name="attending"
                class="tk-visually-hidden"
              >
              <span class="tk-radio-indicator">?</span>
              <span class="tk-radio-text">{{ ctx.ui.rsvpMaybe }}</span>
            </label>

            <label
              class="tk-rsvp-radio-card"
              :class="{ 'is-selected': attending === 'no' }"
            >
              <input
                v-model="attending"
                type="radio"
                value="no"
                name="attending"
                class="tk-visually-hidden"
              >
              <span class="tk-radio-indicator">✕</span>
              <span class="tk-radio-text">{{ ctx.ui.rsvpNo }}</span>
            </label>
          </div>
        </fieldset>

        <!-- Name Field -->
        <div class="tk-rsvp-field">
          <label
            for="rsvp-name"
            class="tk-rsvp-label"
          >
            {{ ctx.ui.rsvpName }} <span class="tk-required">*</span>
          </label>
          <input
            id="rsvp-name"
            v-model="name"
            type="text"
            required
            maxlength="100"
            class="tk-rsvp-input"
            :aria-invalid="!name.trim() && !!errorMessage"
          >
        </div>

        <!-- Party Size Stepper (only if attending !== 'no') -->
        <div
          v-if="attending !== 'no'"
          class="tk-rsvp-field"
        >
          <label
            for="rsvp-party-stepper"
            class="tk-rsvp-label"
          >
            {{ ctx.ui.rsvpPartySize }}
          </label>
          <div
            id="rsvp-party-stepper"
            class="tk-rsvp-stepper"
          >
            <button
              type="button"
              class="tk-stepper-btn"
              :disabled="partySize <= 1"
              aria-label="Kamaytirish"
              @click="handleDecrementParty"
            >
              −
            </button>
            <span class="tk-stepper-val">{{ partySize }}</span>
            <button
              type="button"
              class="tk-stepper-btn"
              :disabled="partySize >= maxParty"
              aria-label="Koʻpaytirish"
              @click="handleIncrementParty"
            >
              +
            </button>
          </div>
        </div>

        <!-- Event Parts Checkboxes (only if > 1 part) -->
        <div
          v-if="visibleParts.length > 1"
          class="tk-rsvp-field"
        >
          <span class="tk-rsvp-label">{{ ctx.ui.rsvpParts }}</span>
          <div class="tk-rsvp-parts-list">
            <label
              v-for="part in visibleParts"
              :key="part.id"
              class="tk-rsvp-part-checkbox"
            >
              <input
                v-model="selectedParts"
                type="checkbox"
                :value="part.id"
              >
              <span>{{ ctx.resolve(part.label) }}</span>
            </label>
          </div>
        </div>

        <!-- Phone Field (if askPhone) -->
        <div
          v-if="rsvpConfig?.askPhone"
          class="tk-rsvp-field"
        >
          <label
            for="rsvp-phone"
            class="tk-rsvp-label"
          >
            {{ ctx.ui.rsvpPhone }}
          </label>
          <input
            id="rsvp-phone"
            v-model="phone"
            type="tel"
            maxlength="30"
            class="tk-rsvp-input"
          >
        </div>

        <!-- Note Field -->
        <div class="tk-rsvp-field">
          <label
            for="rsvp-note"
            class="tk-rsvp-label"
          >
            {{ ctx.ui.rsvpNote }}
          </label>
          <textarea
            id="rsvp-note"
            v-model="note"
            rows="3"
            maxlength="1000"
            class="tk-rsvp-textarea"
          />
        </div>

        <!-- Honeypot (visually hidden, not display:none) -->
        <div
          class="tk-visually-hidden"
          aria-hidden="true"
        >
          <label for="rsvp-website">Website</label>
          <input
            id="rsvp-website"
            v-model="website"
            type="text"
            name="website"
            tabindex="-1"
            autocomplete="off"
          >
        </div>

        <!-- Submit Button -->
        <button
          type="submit"
          class="tk-btn tk-btn-primary tk-rsvp-submit-btn"
          :disabled="isSubmitting"
          :aria-busy="isSubmitting"
        >
          {{ isSubmitting ? ctx.ui.rsvpSubmitting : ctx.ui.rsvpSubmit }}
        </button>
      </form>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-rsvp {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
  max-width: 520px;
  margin: 0 auto;
}

.tk-rsvp-header {
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
  gap: 0.5rem;
}

.tk-rsvp-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
}

.tk-rsvp-note {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-muted);
  margin: 0;
}

.tk-rsvp-deadline {
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 600;
  color: var(--tk-color-primary);
  background-color: color-mix(in srgb, var(--tk-color-primary) 10%, transparent);
  padding: 0.35rem 0.75rem;
  border-radius: var(--tk-radius);
  margin: 0.25rem 0 0;
}

.tk-rsvp-form {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  background-color: var(--tk-color-surface);
  border: 1px solid color-mix(in srgb, var(--tk-color-primary) 20%, transparent);
  border-radius: var(--tk-radius);
  padding: 1.5rem;
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.04);
  text-align: left;
}

.tk-rsvp-fieldset {
  border: none;
  padding: 0;
  margin: 0;
}

.tk-rsvp-attending-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 0.5rem;
}

.tk-rsvp-radio-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 0.35rem;
  padding: 0.875rem 0.5rem;
  border: 1.5px solid color-mix(in srgb, var(--tk-color-text) 15%, transparent);
  border-radius: var(--tk-radius);
  background-color: transparent;
  cursor: pointer;
  text-align: center;
  transition: all 0.15s ease;
  user-select: none;
}

.tk-rsvp-radio-card:hover {
  border-color: var(--tk-color-primary);
}

.tk-rsvp-radio-card.is-selected {
  border-color: var(--tk-color-primary);
  background-color: color-mix(in srgb, var(--tk-color-primary) 12%, transparent);
  color: var(--tk-color-primary);
}

.tk-radio-indicator {
  font-size: 1.125rem;
  font-weight: bold;
}

.tk-radio-text {
  font-family: var(--tk-font-body);
  font-size: 0.8125rem;
  font-weight: 600;
  line-height: 1.25;
}

.tk-rsvp-field {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
  text-align: left;
}

.tk-rsvp-label {
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 600;
  color: var(--tk-color-text);
  text-align: left;
}

.tk-required {
  color: #e53935;
}

.tk-rsvp-input,
.tk-rsvp-textarea {
  width: 100%;
  box-sizing: border-box;
  padding: 0.65rem 0.85rem;
  font-family: var(--tk-font-body);
  font-size: 0.9375rem;
  color: var(--tk-color-text);
  background-color: var(--tk-color-surface);
  border: 1px solid color-mix(in srgb, var(--tk-color-text) 20%, transparent);
  border-radius: var(--tk-radius);
  transition: border-color 0.15s ease, box-shadow 0.15s ease;
}

.tk-rsvp-input:focus,
.tk-rsvp-textarea:focus {
  outline: none;
  border-color: var(--tk-color-primary);
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--tk-color-primary) 20%, transparent);
}

.tk-rsvp-stepper {
  display: inline-flex;
  align-items: center;
  align-self: flex-start;
  gap: 0.75rem;
  background-color: color-mix(in srgb, var(--tk-color-text) 5%, transparent);
  padding: 0.25rem 0.5rem;
  border-radius: var(--tk-radius);
  border: 1px solid color-mix(in srgb, var(--tk-color-text) 15%, transparent);
}

.tk-stepper-btn {
  width: 32px;
  height: 32px;
  border-radius: var(--tk-radius);
  border: none;
  background-color: var(--tk-color-surface);
  color: var(--tk-color-primary);
  font-size: 1.25rem;
  font-weight: bold;
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.1);
  transition: opacity 0.15s;
}

.tk-stepper-btn:disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.tk-stepper-val {
  font-family: var(--tk-font-body);
  font-size: 1.125rem;
  font-weight: 700;
  min-width: 24px;
  text-align: center;
  color: var(--tk-color-text);
}

.tk-rsvp-parts-list {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.tk-rsvp-part-checkbox {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  color: var(--tk-color-text);
  cursor: pointer;
}

.tk-btn-primary {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary);
  border: none;
  border-radius: var(--tk-radius);
  padding: 0.75rem 1.5rem;
  font-family: var(--tk-font-body);
  font-size: 1rem;
  font-weight: 600;
  cursor: pointer;
  transition: opacity 0.15s ease, transform 0.15s ease;
  min-height: 44px;
  display: flex;
  align-items: center;
  justify-content: center;
}

.tk-btn-primary:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.tk-rsvp-alert {
  padding: 0.75rem 1rem;
  background-color: #fee2e2;
  color: #b91c1c;
  border-radius: var(--tk-radius);
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 500;
}

/* Closed and Submitted States */
.tk-rsvp-closed-card,
.tk-rsvp-submitted-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
  padding: 2.25rem 1.5rem;
  background-color: var(--tk-color-surface);
  border: 1px solid color-mix(in srgb, var(--tk-color-primary) 20%, transparent);
  border-radius: var(--tk-radius);
  gap: 1rem;
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.04);
}

.tk-rsvp-closed-title,
.tk-rsvp-submitted-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
}

.tk-rsvp-closed-text,
.tk-rsvp-submitted-text {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  color: var(--tk-color-muted);
  margin: 0;
}

.tk-rsvp-summary {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  width: 100%;
  max-width: 320px;
  background-color: color-mix(in srgb, var(--tk-color-text) 4%, transparent);
  padding: 1rem;
  border-radius: var(--tk-radius);
  margin: 0.5rem 0;
}

.tk-rsvp-summary-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
}

.tk-rsvp-summary-label {
  color: var(--tk-color-muted);
}

.tk-rsvp-summary-val {
  font-weight: 600;
  color: var(--tk-color-text);
}

.tk-rsvp-summary-badge {
  font-weight: 600;
  padding: 0.15rem 0.5rem;
  border-radius: var(--tk-radius);
  font-size: 0.8125rem;
}

.tk-rsvp-summary-badge.is-yes {
  background-color: #dcfce7;
  color: #15803d;
}

.tk-rsvp-summary-badge.is-maybe {
  background-color: #fef9c3;
  color: #854d0e;
}

.tk-rsvp-summary-badge.is-no {
  background-color: #fee2e2;
  color: #b91c1c;
}

.tk-btn-change {
  background-color: transparent;
  color: var(--tk-color-primary);
  border: 1px solid var(--tk-color-primary);
  border-radius: var(--tk-radius);
  padding: 0.5rem 1.25rem;
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.15s ease;
}

.tk-btn-change:hover {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary);
}

/* Visually hidden utility */
.tk-visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}
</style>
