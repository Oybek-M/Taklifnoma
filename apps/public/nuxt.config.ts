// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  modules: ['@nuxt/eslint'],
  devtools: { enabled: false },
  runtimeConfig: {
    apiInternalBase: 'http://127.0.0.1:5199',
    public: {
      siteUrl: 'https://taklif.2007.uz',
    },
  },
  build: {
    transpile: ['@taklifnoma/kit'],
  },
  routeRules: {
    '/__og-image__/**': { swr: false, cache: false },
    '/_og/**': { swr: false, cache: false },
    '/**': {
      swr: 60,
      headers: {
        'X-Content-Type-Options': 'nosniff',
        'Referrer-Policy': 'strict-origin-when-cross-origin',
        'Permissions-Policy': 'camera=(), microphone=(), geolocation=()',
        'Content-Security-Policy': 'default-src \'self\'; img-src \'self\' data:; media-src \'self\'; style-src \'self\' \'unsafe-inline\'; script-src \'self\' \'unsafe-inline\'; connect-src \'self\'; frame-ancestors \'none\'; base-uri \'none\'; form-action \'self\'',
      },
    },
  },
  devServer: {
    port: 3000,
  },
  compatibilityDate: '2026-10-14',
  nitro: {
    typescript: {
      tsConfig: {
        compilerOptions: {
          lib: ['ESNext', 'DOM'],
        },
      },
    },
  },
  eslint: {
    config: {
      stylistic: true,
    },
  },
})
