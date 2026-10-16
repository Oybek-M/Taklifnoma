export interface RsvpInput {
  name: string
  attending: 'yes' | 'no' | 'maybe'
  partySize: number
  parts?: string[]
  phone?: string
  note?: string
  website?: string
}

export interface WishInput {
  name: string
  message: string
  isPrivate?: boolean
  website?: string
}

export interface WishItem {
  id: string
  name: string
  message: string
  createdAt: string
}

export class ServiceError extends Error {
  readonly status: number
  readonly code?: string

  constructor(message: string, status: number, code?: string) {
    super(message)
    this.name = 'ServiceError'
    this.status = status
    this.code = code
  }
}

export interface InvitationServices {
  shareUrl?: string
  submitRsvp(input: RsvpInput): Promise<{ id: string, editToken: string }>
  updateRsvp(id: string, token: string, input: RsvpInput): Promise<void>
  submitWish(input: WishInput): Promise<{ id: string, status: 'Pending' | 'Approved' }>
  listWishes(cursor?: string): Promise<{ items: WishItem[], nextCursor?: string }>
}

export interface FetchServicesOptions {
  baseUrl: string
  slug: string
  groupToken?: string
}

export function createFetchServices(options: FetchServicesOptions): InvitationServices {
  const { baseUrl, slug, groupToken } = options
  const cleanBase = baseUrl.replace(/\/+$/, '')

  return {
    async submitRsvp(input: RsvpInput): Promise<{ id: string, editToken: string }> {
      const gParam = groupToken ? `?g=${encodeURIComponent(groupToken)}` : ''
      const url = `${cleanBase}/api/public/invitations/${encodeURIComponent(slug)}/rsvp${gParam}`

      let res: Response
      try {
        res = await fetch(url, {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify(input),
        })
      }
      catch {
        throw new ServiceError('Network error', 0, 'NETWORK_ERROR')
      }

      if (res.status === 201) {
        return (await res.json()) as { id: string, editToken: string }
      }

      let errData: Record<string, unknown> | null = null
      try {
        errData = (await res.json()) as Record<string, unknown>
      }
      catch {
        // Ignore JSON parse error
      }

      const code = typeof errData?.code === 'string' ? errData.code : undefined
      const msg = typeof errData?.detail === 'string'
        ? errData.detail
        : typeof errData?.title === 'string'
          ? errData.title
          : 'RSVP submission failed'
      throw new ServiceError(msg, res.status, code)
    },

    async updateRsvp(id: string, token: string, input: RsvpInput): Promise<void> {
      const url = `${cleanBase}/api/public/rsvp/${encodeURIComponent(id)}`

      let res: Response
      try {
        res = await fetch(url, {
          method: 'PUT',
          headers: {
            'Content-Type': 'application/json',
            'X-Rsvp-Token': token,
          },
          body: JSON.stringify(input),
        })
      }
      catch {
        throw new ServiceError('Network error', 0, 'NETWORK_ERROR')
      }

      if (res.status === 200 || res.status === 204) {
        return
      }

      let errData: Record<string, unknown> | null = null
      try {
        errData = (await res.json()) as Record<string, unknown>
      }
      catch {
        // Ignore JSON parse error
      }

      const code = typeof errData?.code === 'string' ? errData.code : undefined
      const msg = typeof errData?.detail === 'string'
        ? errData.detail
        : typeof errData?.title === 'string'
          ? errData.title
          : 'RSVP update failed'
      throw new ServiceError(msg, res.status, code)
    },

    async submitWish(input: WishInput): Promise<{ id: string, status: 'Pending' | 'Approved' }> {
      const gParam = groupToken ? `?g=${encodeURIComponent(groupToken)}` : ''
      const url = `${cleanBase}/api/public/invitations/${encodeURIComponent(slug)}/wishes${gParam}`

      let res: Response
      try {
        res = await fetch(url, {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify(input),
        })
      }
      catch {
        throw new ServiceError('Network error', 0, 'NETWORK_ERROR')
      }

      if (res.status === 201) {
        return (await res.json()) as { id: string, status: 'Pending' | 'Approved' }
      }

      let errData: Record<string, unknown> | null = null
      try {
        errData = (await res.json()) as Record<string, unknown>
      }
      catch {
        // Ignore JSON parse error
      }

      const code = typeof errData?.code === 'string' ? errData.code : undefined
      const msg = typeof errData?.detail === 'string'
        ? errData.detail
        : typeof errData?.title === 'string'
          ? errData.title
          : 'Wish submission failed'
      throw new ServiceError(msg, res.status, code)
    },

    async listWishes(cursor?: string): Promise<{ items: WishItem[], nextCursor?: string }> {
      const cParam = cursor ? `?cursor=${encodeURIComponent(cursor)}` : ''
      const url = `${cleanBase}/api/public/invitations/${encodeURIComponent(slug)}/wishes${cParam}`

      let res: Response
      try {
        res = await fetch(url, {
          method: 'GET',
          headers: {
            Accept: 'application/json',
          },
        })
      }
      catch {
        throw new ServiceError('Network error', 0, 'NETWORK_ERROR')
      }

      if (res.ok) {
        return (await res.json()) as { items: WishItem[], nextCursor?: string }
      }

      let errData: Record<string, unknown> | null = null
      try {
        errData = (await res.json()) as Record<string, unknown>
      }
      catch {
        // Ignore JSON parse error
      }

      const code = typeof errData?.code === 'string' ? errData.code : undefined
      const msg = typeof errData?.detail === 'string'
        ? errData.detail
        : typeof errData?.title === 'string'
          ? errData.title
          : 'Failed to list wishes'
      throw new ServiceError(msg, res.status, code)
    },
  }
}
