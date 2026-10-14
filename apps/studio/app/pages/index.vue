<script setup lang="ts">
import { KitHello } from '@taklifnoma/kit'

useSeoMeta({
  title: 'Taklifnoma Studio',
})
</script>

<template>
  <UContainer class="py-8">
    <UCard>
      <template #header>
        <h1 class="text-xl font-semibold">
          Taklifnoma Studio
        </h1>
      </template>

      <p class="mb-4">
        Placeholder page. The frame below renders the shared kit component.
      </p>

      <UButton label="Placeholder action" />

      <div class="phone-frame">
        <KitHello name="studio" />
      </div>
    </UCard>
  </UContainer>
</template>

<style scoped>
.phone-frame {
  width: 390px;
  max-width: 100%;
  margin-top: 1.5rem;
  padding: 1rem;
  border: 1px solid #d4d4d4;
  border-radius: 24px;
}
</style>
