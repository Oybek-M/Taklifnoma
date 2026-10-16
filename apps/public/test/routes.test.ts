import http from 'node:http'
import type { AddressInfo } from 'node:net'
import { fetch, setup } from '@nuxt/test-utils/e2e'
import { afterAll, beforeAll, describe, expect, it } from 'vitest'
import fullDocJson from '../../packages/kit/test/golden/v1-full.json' with { type: 'json' }

let mockServer: http.Server
let mockApiUrl: string

beforeAll(async () => {
  mockServer = http.createServer((req, res) => {
    const url = new URL(req.url || '/', 'http://127.0.0.1')

    if (url.pathname === '/api/public/invitations/gold') {
      res.writeHead(200, {
        'Content-Type': 'application/json',
        'ETag': '"version-123-all"',
      })
      res.end(JSON.stringify({
        slug: 'gold',
        versionId: 'version-123',
        doc: fullDocJson,
      }))
      return
    }

    if (url.pathname === '/api/public/invitations/not-found') {
      res.writeHead(404, { 'Content-Type': 'application/json' })
      res.end(JSON.stringify({ title: 'Not Found' }))
      return
    }

    if (url.pathname === '/api/public/invitations/expired') {
      res.writeHead(410, { 'Content-Type': 'application/json' })
      res.end(JSON.stringify({ title: 'Gone', detail: 'This invitation has expired.' }))
      return
    }

    if (url.pathname === '/api/public/invitations/old-slug') {
      res.writeHead(301, {
        Location: '/api/public/invitations/new-slug' + (url.search || ''),
      })
      res.end()
      return
    }

    if (url.pathname === '/api/public/invitations/timeout') {
      // Intentionally delay longer than the 3000ms timeout
      setTimeout(() => {
        try {
          res.writeHead(200, { 'Content-Type': 'application/json' })
          res.end(JSON.stringify({ slug: 'timeout', doc: fullDocJson }))
        }
        catch {
          // Client already aborted
        }
      }, 4000)
      return
    }

    res.writeHead(404)
    res.end()
  })

  await new Promise<void>((resolve) => {
    mockServer.listen(0, '127.0.0.1', () => {
      const addr = mockServer.address() as AddressInfo
      mockApiUrl = `http://127.0.0.1:${addr.port}`
      resolve()
    })
  })

  process.env.NUXT_API_INTERNAL_BASE = mockApiUrl
})

afterAll(async () => {
  if (mockServer) {
    await new Promise<void>((resolve) => {
      mockServer.close(() => resolve())
    })
  }
})

await setup({
  server: true,
  browser: false,
})

describe('Public SSR Route Integration Tests', { timeout: 60000 }, () => {
  it('GET /gold returns 200 with rendered SSR HTML, meta tags, and security headers', async () => {
    const res = await fetch('/gold')
    expect(res.status).toBe(200)

    // Security headers verification
    expect(res.headers.get('x-content-type-options')).toBe('nosniff')
    expect(res.headers.get('referrer-policy')).toBe('strict-origin-when-cross-origin')
    expect(res.headers.get('permissions-policy')).toContain('camera=()')
    expect(res.headers.get('content-security-policy')).toContain('default-src \'self\'')

    const body = await res.text()
    expect(body).toContain('Nahor oshi')
    expect(body).toContain('Mumtoz to&#39;yxonasi')
    expect(body).toContain('<meta property="og:type" content="website">')
    expect(body).toContain('<meta property="og:url" content="https://taklif.2007.uz/gold">')
    expect(body).toContain('<meta name="robots" content="noindex, nofollow">')
  })

  it('GET /not-found returns 404 with localized error message', async () => {
    const res = await fetch('/not-found')
    expect(res.status).toBe(404)
    const body = await res.text()
    expect(body).toContain('404')
    expect(body).toContain('Taklifnoma topilmadi')
  })

  it('GET /expired returns 410 with localized error message', async () => {
    const res = await fetch('/expired')
    expect(res.status).toBe(410)
    const body = await res.text()
    expect(body).toContain('410')
    expect(body).toContain('Bu taklifnoma muddati tugagan')
  })

  it('GET /old-slug follows redirect with 301 to new slug keeping query', async () => {
    const res = await fetch('/old-slug?to=Jasur&lang=uz-Latn', {
      redirect: 'manual',
    })
    expect(res.status).toBe(301)
    const location = res.headers.get('location')
    expect(location).toContain('/new-slug')
    expect(location).toContain('to=Jasur')
    expect(location).toContain('lang=uz-Latn')
  })

  it('GET /timeout returns 503 on 3-second timeout', async () => {
    const res = await fetch('/timeout')
    expect(res.status).toBe(503)
    const body = await res.text()
    expect(body).toContain('503')
    expect(body).toContain('Vaqtincha mavjud emas, birozdan so\'ng urinib ko\'ring')
  })

  it('GET /gold/calendar/nahor.ics returns valid RFC 5545 calendar with proper headers', async () => {
    const res = await fetch('/gold/calendar/nahor.ics')
    expect(res.status).toBe(200)
    expect(res.headers.get('content-type')).toBe('text/calendar; charset=utf-8')
    expect(res.headers.get('content-disposition')).toBe('attachment; filename="gold-nahor.ics"')

    const body = await res.text()
    expect(body).toContain('BEGIN:VCALENDAR\r\n')
    expect(body).toContain('PRODID:-//Taklifnoma//EN\r\n')
    expect(body).toContain('BEGIN:VTIMEZONE\r\nTZID:Asia/Tashkent\r\n')
    expect(body).toContain('UID:version-123-nahor@taklif.2007.uz\r\n')
    expect(body).toContain('DTSTART;TZID=Asia/Tashkent:20261025T070000\r\n')
    expect(body).toContain('DTEND;TZID=Asia/Tashkent:20261025T090000\r\n')
    expect(body).toContain('SUMMARY:Nahor oshi — Anvar va Laylo nikoh to\'yi\r\n')
    expect(body).toContain('END:VCALENDAR\r\n')
  })

  it('GET / returns minimal placeholder with noindex', async () => {
    const res = await fetch('/')
    expect(res.status).toBe(200)
    const body = await res.text()
    expect(body).toContain('Taklifnoma — elektron taklifnomalar')
    expect(body).toContain('<meta name="robots" content="noindex, nofollow">')
  })

  it('GET /__preview returns 404 outside dev mode', async () => {
    const res = await fetch('/__preview')
    expect(res.status).toBe(404)
  })

  it('GET /og/gold.jpg returns 200 image/jpeg under 200 KB', async () => {
    const res = await fetch('/og/gold.jpg')
    if (res.status !== 200) {
      console.log('GET /og/gold.jpg STATUS:', res.status, await res.text())
    }
    expect(res.status).toBe(200)
    expect(res.headers.get('content-type')).toBe('image/jpeg')
    expect(res.headers.get('x-content-type-options')).toBe('nosniff')
    expect(res.headers.get('cache-control')).toContain('public, max-age=86400')

    const buf = await res.arrayBuffer()
    expect(buf.byteLength).toBeGreaterThan(5000)
    expect(buf.byteLength).toBeLessThan(200 * 1024)

    // Check JPEG header FF D8
    const bytes = new Uint8Array(buf)
    expect(bytes[0]).toBe(0xFF)
    expect(bytes[1]).toBe(0xD8)
  })

  it('GET /og/gold.jpg?v=v123 sets immutable cache header', async () => {
    const res = await fetch('/og/gold.jpg?v=v123')
    expect(res.status).toBe(200)
    expect(res.headers.get('cache-control')).toContain('immutable')
  })

  it('GET /og/not-found.jpg returns 404 with generic image body', async () => {
    const res = await fetch('/og/not-found.jpg')
    expect(res.status).toBe(404)
    expect(res.headers.get('content-type')).toBe('image/jpeg')

    const buf = await res.arrayBuffer()
    expect(buf.byteLength).toBeGreaterThan(5000)
    expect(buf.byteLength).toBeLessThan(200 * 1024)

    const bytes = new Uint8Array(buf)
    expect(bytes[0]).toBe(0xFF)
    expect(bytes[1]).toBe(0xD8)
  })

  it('GET /og/gold.jpg ignores "to" parameter — bytes are identical', async () => {
    const res1 = await fetch('/og/gold.jpg?to=Jasur')
    const res2 = await fetch('/og/gold.jpg?to=Dilnoza')

    expect(res1.status).toBe(200)
    expect(res2.status).toBe(200)

    const buf1 = Buffer.from(await res1.arrayBuffer())
    const buf2 = Buffer.from(await res2.arrayBuffer())

    expect(buf1.equals(buf2)).toBe(true)
  })
})
