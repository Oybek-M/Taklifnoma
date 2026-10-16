<script setup lang="ts">
import type { ServiceError, WishInput, WishItem } from '../../render/services.js'
import type { WishesSection } from '../../schema/index.js'
import { computed, onMounted, ref } from 'vue'
import { formatShortDate } from '../../datetime/format.js'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'

const props = defineProps<{
  section: WishesSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const wishes = ref<WishItem[]>([])
const nextCursor = ref<string | undefined>(undefined)
const isLoadingList = ref(false)
const isLoadingMore = ref(false)
const isSubmitting = ref(false)
const hasLoadedOnce = ref(false)
const errorMessage = ref<string | null>(null)
const successNote = ref<string | null>(null)

// Form fields
const name = ref(ctx.guestName || '')
const message = ref('')
const isPrivate = ref(false)
const website = ref('')

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title)
  }
  return ''
})

const allowsPrivate = computed(() => {
  return props.section.props.allowPrivate !== false
})

const messageLength = computed(() => message.value.length)

function mapServiceError(err: unknown): string {
  if (err && typeof err === 'object' && 'status' in err) {
    const se = err as ServiceError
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

function formatWishDate(iso: string): string {
  try {
    return formatShortDate(iso, ctx.locale)
  }
  catch {
    return ''
  }
}

async function loadInitialWishes() {
  if (!ctx.services?.listWishes) {
    hasLoadedOnce.value = true
    return
  }

  isLoadingList.value = true
  try {
    const res = await ctx.services.listWishes()
    wishes.value = res.items || []
    nextCursor.value = res.nextCursor
  }
  catch (err) {
    // Graceful degradation for list failure
    console.error('Failed to load wishes list:', err)
  }
  finally {
    isLoadingList.value = false
    hasLoadedOnce.value = true
  }
}

async function handleLoadMore() {
  if (isLoadingMore.value || !nextCursor.value || !ctx.services?.listWishes) return

  isLoadingMore.value = true
  try {
    const res = await ctx.services.listWishes(nextCursor.value)
    if (res.items && res.items.length > 0) {
      const existingIds = new Set(wishes.value.map(w => w.id))
      for (const item of res.items) {
        if (!existingIds.has(item.id)) {
          wishes.value.push(item)
          existingIds.add(item.id)
        }
      }
    }
    nextCursor.value = res.nextCursor
  }
  catch (err) {
    errorMessage.value = mapServiceError(err)
  }
  finally {
    isLoadingMore.value = false
  }
}

async function handleSubmit() {
  if (isSubmitting.value) return

  errorMessage.value = null
  successNote.value = null

  const trimmedName = name.value.trim()
  if (!trimmedName) {
    errorMessage.value = ctx.ui.errorRequiredName
    return
  }

  const trimmedMessage = message.value.trim()
  if (!trimmedMessage) {
    errorMessage.value = ctx.ui.errorRequiredMessage
    return
  }

  if (!ctx.services || !ctx.services.submitWish) {
    errorMessage.value = ctx.ui.previewModeNotice
    return
  }

  const payload: WishInput = {
    name: trimmedName,
    message: trimmedMessage,
    isPrivate: allowsPrivate.value && isPrivate.value ? true : undefined,
    website: website.value.trim() || undefined,
  }

  isSubmitting.value = true

  try {
    const res = await ctx.services.submitWish(payload)

    if (res.status === 'Pending') {
      successNote.value = ctx.ui.wishesPendingNote
    }
    else if (res.status === 'Approved') {
      if (!payload.isPrivate) {
        const optimisticWish: WishItem = {
          id: res.id,
          name: trimmedName,
          message: trimmedMessage,
          createdAt: new Date(ctx.now ?? Date.now()).toISOString(),
        }
        wishes.value.unshift(optimisticWish)
      }
    }

    message.value = ''
    isPrivate.value = false
  }
  catch (err) {
    errorMessage.value = mapServiceError(err)
  }
  finally {
    isSubmitting.value = false
  }
}

onMounted(() => {
  loadInitialWishes()
})
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div class="tk-wishes">
      <!-- Section Header -->
      <div class="tk-wishes-header">
        <h2 class="tk-wishes-title">
          {{ resolvedTitle || ctx.ui.wishesTitle }}
        </h2>
      </div>

      <!-- Wishes Form Card -->
      <form
        class="tk-wishes-form-card"
        @submit.prevent="handleSubmit"
      >
        <!-- Alerts -->
        <div
          v-if="errorMessage"
          class="tk-wishes-alert is-error"
          role="alert"
          aria-live="assertive"
        >
          {{ errorMessage }}
        </div>

        <div
          v-if="successNote"
          class="tk-wishes-alert is-success"
          role="status"
          aria-live="polite"
        >
          {{ successNote }}
        </div>

        <!-- Name Field -->
        <div class="tk-wishes-field">
          <label
            for="wishes-name"
            class="tk-wishes-label"
          >
            {{ ctx.ui.wishesName }} <span class="tk-required">*</span>
          </label>
          <input
            id="wishes-name"
            v-model="name"
            type="text"
            required
            maxlength="100"
            class="tk-wishes-input"
            :aria-invalid="!name.trim() && !!errorMessage"
          >
        </div>

        <!-- Message Field with counter -->
        <div class="tk-wishes-field">
          <div class="tk-wishes-label-row">
            <label
              for="wishes-message"
              class="tk-wishes-label"
            >
              {{ ctx.ui.wishesMessage }} <span class="tk-required">*</span>
            </label>
            <span
              class="tk-wishes-counter"
              :class="{ 'is-limit': messageLength >= 1000 }"
            >
              {{ messageLength }}/1000
            </span>
          </div>
          <textarea
            id="wishes-message"
            v-model="message"
            rows="3"
            required
            maxlength="1000"
            class="tk-wishes-textarea"
            :aria-invalid="!message.trim() && !!errorMessage"
          />
        </div>

        <!-- Private Checkbox (if allowed) -->
        <div
          v-if="allowsPrivate"
          class="tk-wishes-field"
        >
          <label class="tk-wishes-checkbox-label">
            <input
              v-model="isPrivate"
              type="checkbox"
              class="tk-wishes-checkbox"
            >
            <span>{{ ctx.ui.wishesPrivate }}</span>
          </label>
        </div>

        <!-- Honeypot (visually hidden, not display:none) -->
        <div
          class="tk-visually-hidden"
          aria-hidden="true"
        >
          <label for="wishes-website">Website</label>
          <input
            id="wishes-website"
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
          class="tk-btn tk-btn-primary tk-wishes-submit-btn"
          :disabled="isSubmitting"
          :aria-busy="isSubmitting"
        >
          {{ isSubmitting ? ctx.ui.wishesSubmitting : ctx.ui.wishesSubmit }}
        </button>
      </form>

      <!-- Wishes List Section -->
      <div class="tk-wishes-list-wrapper">
        <!-- Loading initial skeleton/spinner -->
        <div
          v-if="isLoadingList"
          class="tk-wishes-loading"
        >
          <div class="tk-wishes-spinner" />
          <span>{{ ctx.ui.wishesLoading }}</span>
        </div>

        <!-- Empty State -->
        <div
          v-else-if="hasLoadedOnce && wishes.length === 0"
          class="tk-wishes-empty"
        >
          <p>{{ ctx.ui.wishesEmpty }}</p>
        </div>

        <!-- Wishes Items -->
        <div
          v-else-if="wishes.length > 0"
          class="tk-wishes-items"
        >
          <article
            v-for="wish in wishes"
            :key="wish.id"
            class="tk-wish-card"
          >
            <div class="tk-wish-card-header">
              <span class="tk-wish-author">{{ wish.name }}</span>
              <time
                v-if="wish.createdAt"
                :datetime="wish.createdAt"
                class="tk-wish-date"
              >
                {{ formatWishDate(wish.createdAt) }}
              </time>
            </div>
            <!-- Zero v-html: message is securely interpolated as text -->
            <p class="tk-wish-message">
              {{ wish.message }}
            </p>
          </article>
        </div>

        <!-- Paging / Load More Button -->
        <div
          v-if="nextCursor"
          class="tk-wishes-pagination"
        >
          <button
            type="button"
            class="tk-btn tk-btn-outline tk-wishes-load-more"
            :disabled="isLoadingMore"
            @click="handleLoadMore"
          >
            {{ isLoadingMore ? ctx.ui.wishesLoading : ctx.ui.wishesLoadMore }}
          </button>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-wishes {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1.5);
  width: 100%;
  max-width: 520px;
  margin: 0 auto;
}

.tk-wishes-header {
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
}

.tk-wishes-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
}

.tk-wishes-form-card {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  padding: 1.25rem;
  background-color: var(--tk-color-surface);
  border-radius: var(--tk-radius);
  border: 1px solid color-mix(in srgb, var(--tk-color-primary) 18%, transparent);
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.05);
  text-align: left;
}

.tk-wishes-field {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
  text-align: left;
}

.tk-wishes-label-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.tk-wishes-label {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
  font-weight: 500;
  color: var(--tk-color-text);
  text-align: left;
}

.tk-wishes-counter {
  font-size: 0.75rem;
  color: var(--tk-color-muted);
}

.tk-wishes-counter.is-limit {
  color: #dc2626;
  font-weight: 600;
}

.tk-required {
  color: #dc2626;
}

.tk-wishes-input,
.tk-wishes-textarea {
  width: 100%;
  box-sizing: border-box;
  padding: 0.625rem 0.75rem;
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
  color: var(--tk-color-text);
  background-color: var(--tk-color-bg);
  border: 1px solid color-mix(in srgb, var(--tk-color-muted) 35%, transparent);
  border-radius: var(--tk-radius);
  outline: none;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;
}

.tk-wishes-input:focus,
.tk-wishes-textarea:focus {
  border-color: var(--tk-color-primary);
  box-shadow: 0 0 0 2px color-mix(in srgb, var(--tk-color-primary) 20%, transparent);
}

.tk-wishes-checkbox-label {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
  color: var(--tk-color-text);
  cursor: pointer;
  user-select: none;
  text-align: left;
}

.tk-wishes-checkbox {
  width: 1.125rem;
  height: 1.125rem;
  accent-color: var(--tk-color-primary);
  cursor: pointer;
}

.tk-wishes-alert {
  padding: 0.625rem 0.875rem;
  border-radius: var(--tk-radius);
  font-size: var(--tk-text-0);
  line-height: 1.4;
}

.tk-wishes-alert.is-error {
  background-color: color-mix(in srgb, #dc2626 12%, var(--tk-color-surface));
  border: 1px solid color-mix(in srgb, #dc2626 30%, transparent);
  color: #b91c1c;
}

.tk-wishes-alert.is-success {
  background-color: color-mix(in srgb, #16a34a 12%, var(--tk-color-surface));
  border: 1px solid color-mix(in srgb, #16a34a 30%, transparent);
  color: #15803d;
}

.tk-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 0.75rem 1.25rem;
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
  font-weight: 600;
  border-radius: var(--tk-radius);
  cursor: pointer;
  transition: opacity 0.15s ease, transform 0.15s ease;
  border: none;
}

.tk-btn:active:not(:disabled) {
  transform: translateY(1px);
}

.tk-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.tk-btn-primary {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary, #ffffff);
}

.tk-btn-outline {
  background-color: transparent;
  border: 1px solid var(--tk-color-primary);
  color: var(--tk-color-primary);
}

.tk-btn-outline:hover:not(:disabled) {
  background-color: color-mix(in srgb, var(--tk-color-primary) 10%, transparent);
}

.tk-wishes-submit-btn {
  width: 100%;
  margin-top: 0.25rem;
}

/* Wishes List */
.tk-wishes-list-wrapper {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.tk-wishes-loading,
.tk-wishes-empty {
  text-align: center;
  padding: 2rem 1rem;
  color: var(--tk-color-muted);
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
}

.tk-wishes-spinner {
  width: 1.5rem;
  height: 1.5rem;
  border: 2px solid color-mix(in srgb, var(--tk-color-primary) 25%, transparent);
  border-top-color: var(--tk-color-primary);
  border-radius: 50%;
  animation: tk-spin 0.8s linear infinite;
  margin: 0 auto 0.5rem auto;
}

@keyframes tk-spin {
  to {
    transform: rotate(360deg);
  }
}

.tk-wishes-items {
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
}

.tk-wish-card {
  padding: 1rem;
  background-color: var(--tk-color-surface);
  border-radius: var(--tk-radius);
  border: 1px solid color-mix(in srgb, var(--tk-color-muted) 15%, transparent);
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.03);
  text-align: left;
}

.tk-wish-card-header {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.2rem;
  margin-bottom: 0.5rem;
  text-align: left;
}

.tk-wish-author {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
  font-weight: 600;
  color: var(--tk-color-primary);
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  text-overflow: ellipsis;
  word-break: break-word;
  text-align: left;
}

.tk-wish-date {
  font-size: 0.75rem;
  color: var(--tk-color-muted);
  white-space: nowrap;
  text-align: left;
}

.tk-wish-message {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-0);
  line-height: 1.5;
  color: var(--tk-color-text);
  margin: 0;
  white-space: pre-wrap;
  word-break: break-word;
  text-align: left;
}

.tk-wishes-pagination {
  display: flex;
  justify-content: center;
  padding-top: 0.5rem;
}

.tk-wishes-load-more {
  min-width: 160px;
}

/* Visually hidden for accessible honeypots */
.tk-visually-hidden {
  position: absolute !important;
  width: 1px !important;
  height: 1px !important;
  padding: 0 !important;
  margin: -1px !important;
  overflow: hidden !important;
  clip: rect(0, 0, 0, 0) !important;
  white-space: nowrap !important;
  border: 0 !important;
}
</style>
