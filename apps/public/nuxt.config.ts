import fs from 'node:fs'
import { createRequire } from 'node:module'
import path from 'node:path'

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
    '/og/**': { swr: false, cache: false },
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
    externals: {
      external: ['@napi-rs/canvas'],
    },
    hooks: {
      compiled: (nitro) => {
        const serverDir = nitro.options.output.serverDir
        if (!serverDir) return
        const destBase = path.join(serverDir, 'node_modules/@napi-rs')
        if (!fs.existsSync(destBase)) return

        for (const pkg of fs.readdirSync(destBase)) {
          const pkgDir = path.join(destBase, pkg)
          const datFile = path.join(pkgDir, 'icudtl.dat')
          if (!fs.existsSync(datFile)) {
            try {
              const require = createRequire(import.meta.url)
              const resolved = require.resolve(`@napi-rs/${pkg}/package.json`)
              const srcDat = path.join(path.dirname(resolved), 'icudtl.dat')
              if (fs.existsSync(srcDat)) {
                fs.copyFileSync(srcDat, datFile)
              }
            }
            catch {
              // Ignore copy errors
            }
          }
        }
      },
    },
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
