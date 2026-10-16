import type { InvitationDocument, Locale, Part } from '@taklifnoma/kit'
import { buildPartIcs } from '@taklifnoma/kit/calendar'
import { createError, defineEventHandler, getQuery, getRouterParam, setHeader } from 'h3'

interface PublicSnapshot {
  slug: string
  versionId?: string
  doc: InvitationDocument
}

export default defineEventHandler(async (event) => {
  const slug = getRouterParam(event, 'slug')
  const partParam = getRouterParam(event, 'partId') || ''
  if (!partParam.endsWith('.ics')) {
    throw createError({ statusCode: 404, statusMessage: 'Not Found' })
  }
  const partId = partParam.slice(0, -4)

  if (!slug || !partId) {
    throw createError({ statusCode: 404, statusMessage: 'Not Found' })
  }

  const query = getQuery(event)
  const g = typeof query.g === 'string' ? query.g : undefined
  const lang = typeof query.lang === 'string' ? query.lang : undefined

  const config = useRuntimeConfig(event)
  const apiBase = config.apiInternalBase || 'http://127.0.0.1:5199'
  const siteUrl = (config.public?.siteUrl as string) || 'https://taklif.2007.uz'

  const apiUrl = `${apiBase.replace(/\/+$/, '')}/api/public/invitations/${encodeURIComponent(slug)}${g ? `?g=${encodeURIComponent(g)}` : ''}`

  let snapshot: PublicSnapshot
  try {
    snapshot = await $fetch<PublicSnapshot>(apiUrl, {
      headers: {
        Accept: 'application/json',
      },
      timeout: 3000,
    })
  }
  catch (err: unknown) {
    const fetchErr = err as { response?: { status?: number }, statusCode?: number }
    const status = fetchErr?.response?.status || fetchErr?.statusCode || 500
    if (status === 404 || status === 410) {
      throw createError({
        statusCode: status,
        statusMessage: status === 404 ? 'Invitation not found' : 'Invitation expired',
      })
    }
    throw createError({
      statusCode: 503,
      statusMessage: 'Temporary unavailable',
    })
  }

  if (!snapshot || !snapshot.doc) {
    throw createError({ statusCode: 404, statusMessage: 'Invitation not found' })
  }

  const part = snapshot.doc.event?.parts?.find((p: Part) => p.id === partId)
  if (!part) {
    throw createError({ statusCode: 404, statusMessage: 'Part not found' })
  }

  const uid = `${snapshot.versionId || slug}-${part.id}@taklif.2007.uz`
  const pageUrl = `${siteUrl.replace(/\/+$/, '')}/${encodeURIComponent(slug)}`
  const locales = snapshot.doc.locales as readonly string[] | undefined
  const locale: Locale = (lang && locales && locales.includes(lang))
    ? (lang as Locale)
    : (snapshot.doc.defaultLocale || 'uz-Latn')

  const icsBody = buildPartIcs({
    uid,
    part,
    doc: snapshot.doc,
    locale,
    pageUrl,
  })

  setHeader(event, 'Content-Type', 'text/calendar; charset=utf-8')
  setHeader(event, 'Content-Disposition', `attachment; filename="${slug}-${partId}.ics"`)

  return icsBody
})
