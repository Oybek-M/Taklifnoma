import { defineEventHandler, getQuery } from 'h3'

export default defineEventHandler((event) => {
  // Only process GET requests that contain query strings
  if (event.method !== 'GET') {
    return
  }

  const url = event.node.req.url
  if (!url || !url.includes('to=')) {
    return
  }

  const query = getQuery(event)
  if ('to' in query) {
    const { to: _to, ...restQuery } = query
    const pathname = url.split('?')[0] || '/'
    const searchParams = new URLSearchParams()
    for (const [key, value] of Object.entries(restQuery)) {
      if (Array.isArray(value)) {
        for (const v of value) {
          searchParams.append(key, String(v))
        }
      }
      else if (value !== undefined) {
        searchParams.append(key, String(value))
      }
    }
    const qs = searchParams.toString()
    event.node.req.url = qs ? `${pathname}?${qs}` : pathname
  }
})
