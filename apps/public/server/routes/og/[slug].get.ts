import type { InvitationDocument } from '@taklifnoma/kit'
import {
  createError,
  defineEventHandler,
  getQuery,
  getRouterParam,
  setHeader,
  setResponseStatus,
} from 'h3'
import {
  getCachedOgImage,
  renderOgImage,
  setCachedOgImage,
} from '../../utils/og-renderer'

interface PublicSnapshot {
  slug: string
  versionId?: string
  doc: InvitationDocument
}

export default defineEventHandler(async (event) => {
  try {
    const rawSlug = getRouterParam(event, 'slug') || ''
    if (!rawSlug.endsWith('.jpg')) {
      throw createError({ statusCode: 404, statusMessage: 'Not Found' })
    }
    const slug = rawSlug.slice(0, -4)

    if (!slug) {
      throw createError({ statusCode: 404, statusMessage: 'Not Found' })
    }

    setHeader(event, 'Content-Type', 'image/jpeg')
    setHeader(event, 'X-Content-Type-Options', 'nosniff')

    const query = getQuery(event)
    const v = typeof query.v === 'string' ? query.v : undefined
    const g = typeof query.g === 'string' ? query.g : undefined

    // Memory cache key: slug + v + g (Spec §1.6)
    const cacheKey = `${slug}:${v || ''}:${g || ''}`
    const cached = getCachedOgImage(cacheKey)
    if (cached) {
      const cacheControl = v
        ? 'public, max-age=86400, immutable'
        : 'public, max-age=86400'
      setHeader(event, 'Cache-Control', cacheControl)
      return cached
    }

    // Handle generic default request
    if (slug === 'default') {
      setHeader(event, 'Cache-Control', 'public, max-age=86400, immutable')
      const genericBuf = await renderOgImage(null, { generic: true })
      setCachedOgImage(cacheKey, genericBuf)
      return genericBuf
    }

    const config = useRuntimeConfig(event)
    const apiBase = config.apiInternalBase || 'http://127.0.0.1:5199'
    const apiUrl = `${apiBase.replace(/\/+$/, '')}/api/public/invitations/${encodeURIComponent(slug)}${g ? `?g=${encodeURIComponent(g)}` : ''}`

    let snapshot: PublicSnapshot | null = null
    let isNotFound = false

    try {
      snapshot = await $fetch<PublicSnapshot>(apiUrl, {
        headers: { Accept: 'application/json' },
        timeout: 3000,
      })
    }
    catch (err: unknown) {
      const fetchErr = err as { response?: { status?: number }, statusCode?: number }
      const status = fetchErr?.response?.status || fetchErr?.statusCode || 500
      if (status === 404 || status === 410) {
        isNotFound = true
      }
      else {
        throw createError({
          statusCode: 503,
          statusMessage: 'Temporary unavailable',
        })
      }
    }

    if (isNotFound || !snapshot || !snapshot.doc) {
      // Spec §1.5: On a 404 from the API → return the generic image with a 404 status.
      setResponseStatus(event, 404)
      setHeader(event, 'Cache-Control', 'no-cache')
      return await renderOgImage(null, { generic: true })
    }

    const buf = await renderOgImage(snapshot)
    setCachedOgImage(cacheKey, buf)

    const cacheControl = v
      ? 'public, max-age=86400, immutable'
      : 'public, max-age=86400'
    setHeader(event, 'Cache-Control', cacheControl)

    return buf
  }
  catch (err: unknown) {
    const httpErr = err as { statusCode?: number }
    if (httpErr?.statusCode !== 404 && httpErr?.statusCode !== 503) {
      console.error('OG ROUTE CRASH:', err)
    }
    throw err
  }
})
