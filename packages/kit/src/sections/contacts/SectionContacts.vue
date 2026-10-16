<script setup lang="ts">
import type { ContactsSection } from '../../schema/index.js'
import { computed } from 'vue'
import { useRendererContext } from '../../render/context.js'
import SectionShell from '../../render/SectionShell.vue'
import TkIcon from '../../render/TkIcon.vue'

const props = defineProps<{
  section: ContactsSection
  selected?: boolean
}>()

const ctx = useRendererContext()

const resolvedTitle = computed(() => {
  if (props.section.props.title) {
    return ctx.resolve(props.section.props.title)
  }
  return ''
})

const contacts = computed(() => ctx.doc.event.contacts ?? [])
</script>

<template>
  <SectionShell
    :section="section"
    :selected="selected"
  >
    <div
      class="tk-contacts"
      :class="`tk-contacts-${section.variant}`"
    >
      <h2
        v-if="resolvedTitle"
        class="tk-contacts-title"
      >
        {{ resolvedTitle }}
      </h2>

      <div class="tk-contacts-list">
        <div
          v-for="(contact, idx) in contacts"
          :key="idx"
          class="tk-contact-item"
        >
          <span class="tk-contact-label">{{ ctx.resolve(contact.label) }}</span>

          <div class="tk-contact-buttons">
            <a
              v-if="contact.phone"
              :href="`tel:${contact.phone}`"
              class="tk-btn tk-btn-phone"
            >
              <TkIcon name="phone" />
              <span>{{ contact.phone }}</span>
            </a>

            <a
              v-if="contact.telegram"
              :href="`https://t.me/${contact.telegram}`"
              target="_blank"
              rel="noopener noreferrer"
              class="tk-btn tk-btn-tg"
            >
              <TkIcon name="telegram" />
              <span>@{{ contact.telegram }}</span>
            </a>
          </div>
        </div>
      </div>
    </div>
  </SectionShell>
</template>

<style scoped>
.tk-contacts {
  display: flex;
  flex-direction: column;
  gap: calc(var(--tk-space) * 1);
  width: 100%;
}

.tk-contacts-title {
  font-family: var(--tk-font-display);
  font-size: var(--tk-text-3);
  font-weight: 600;
  color: var(--tk-color-primary);
  margin: 0;
  text-align: inherit;
}

.tk-contacts-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  width: 100%;
}

.tk-contact-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.5rem;
}

.tk-contact-label {
  font-family: var(--tk-font-body);
  font-size: var(--tk-text-1);
  font-weight: 600;
  color: var(--tk-color-text);
}

.tk-contact-buttons {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 0.5rem;
}

.tk-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 0.5rem;
  padding: 0.5rem 1rem;
  font-family: var(--tk-font-body);
  font-size: 0.875rem;
  font-weight: 500;
  border-radius: var(--tk-radius);
  text-decoration: none;
  background-color: var(--tk-color-surface);
  color: var(--tk-color-primary);
  border: 1px solid var(--tk-color-primary);
  transition: all 0.15s ease;
  min-height: 40px;
}

.tk-btn:hover {
  background-color: var(--tk-color-primary);
  color: var(--tk-color-on-primary);
}
</style>
