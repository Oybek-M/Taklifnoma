// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  modules: ['@nuxt/ui', '@nuxt/eslint'],
  ssr: false,
  devtools: { enabled: true },
  css: ['~/assets/css/main.css'],
  build: {
    transpile: ['@taklifnoma/kit'],
  },
  devServer: {
    port: 3001,
  },
  compatibilityDate: '2026-10-14',
  eslint: {
    config: {
      stylistic: true,
    },
  },
})
