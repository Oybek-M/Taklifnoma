// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  modules: ['@nuxt/eslint'],
  devtools: { enabled: false },
  build: {
    transpile: ['@taklifnoma/kit'],
  },
  devServer: {
    port: 3000,
  },
  compatibilityDate: '2026-10-14',
  eslint: {
    config: {
      stylistic: true,
    },
  },
})
