<script setup lang="ts">
import { KitHello } from '@taklifnoma/kit'

const route = useRoute()
const slug = computed(() => {
  const value = route.params.slug
  return (Array.isArray(value) ? value[0] : value) ?? ''
})

useSeoMeta({
  title: () => `Invitation ${slug.value}`,
  ogTitle: () => `Invitation ${slug.value}`,
  ogDescription: () => `Placeholder description for the invitation "${slug.value}".`,
})
</script>

<template>
  <main class="invitation">
    <KitHello :name="slug" />
  </main>
</template>

<style scoped>
.invitation {
  max-width: 390px;
  margin: 0 auto;
  padding: 1rem;
}
</style>
