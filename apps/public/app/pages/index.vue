<script setup lang="ts">
const config = useRuntimeConfig()
const siteUrl = (config.public?.siteUrl as string) || 'https://taklif.2007.uz'
const defaultOg = `${siteUrl.replace(/\/+$/, '')}/og/default.jpg`

useSeoMeta({
  title: 'Taklifnoma — elektron taklifnomalar',
  description: 'Toʻy va tantanalar uchun zamonaviy elektron taklifnomalar.',
  robots: 'noindex, nofollow',
  ogImage: defaultOg,
  ogImageWidth: 1200,
  ogImageHeight: 630,
  ogImageType: 'image/jpeg',
})
</script>

<template>
  <main class="landing">
    <h1>Taklifnoma</h1>
    <p>Taklifnoma — elektron taklifnomalar</p>
  </main>
</template>

<style scoped>
.landing {
  display: grid;
  min-height: 100vh;
  place-content: center;
  padding: 1rem;
  font-family: system-ui, sans-serif;
  text-align: center;
}

.landing h1 {
  margin: 0 0 0.5rem;
  font-size: 1.75rem;
}

.landing p {
  margin: 0;
  color: #78716c;
}
</style>
