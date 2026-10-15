import * as z from 'zod'
import {
  MAX_CONTACTS,
  MAX_HOSTS,
  MAX_PARTS,
  MAX_PEOPLE,
  TEXT_MEDIUM,
  TEXT_SHORT,
} from './limits.js'
import {
  HttpsUrl,
  LocalId,
  localized,
  Phone,
  TelegramUsername,
} from './primitives.js'

export const PersonRole = z.enum(['groom', 'bride', 'celebrant', 'child', 'other'])
export type PersonRole = z.infer<typeof PersonRole>

export const Person = z.strictObject({
  role: PersonRole,
  name: localized(TEXT_SHORT),
})
export type Person = z.infer<typeof Person>

export const HostSide = z.enum(['groom', 'bride', 'host'])
export type HostSide = z.infer<typeof HostSide>

export const Host = z.strictObject({
  side: HostSide,
  label: localized(TEXT_SHORT),
  members: z.array(localized(TEXT_SHORT)).max(6).optional(),
})
export type Host = z.infer<typeof Host>

export const Venue = z.strictObject({
  name: localized(TEXT_SHORT),
  address: localized(TEXT_MEDIUM),
  landmark: localized(TEXT_MEDIUM).optional(),
  geo: z
    .strictObject({
      lat: z.number().min(-90).max(90),
      lon: z.number().min(-180).max(180),
    })
    .optional(),
  links: z
    .strictObject({
      yandex: HttpsUrl.optional(),
      google: HttpsUrl.optional(),
      twogis: HttpsUrl.optional(),
    })
    .optional(),
  phone: Phone.optional(),
})
export type Venue = z.infer<typeof Venue>

export const PartKind = z.enum([
  'nahor_oshi',
  'nikoh',
  'kechki_tuy',
  'qiz_oshi',
  'fotiha',
  'kelin_salom',
  'other',
])
export type PartKind = z.infer<typeof PartKind>

export const Part = z.strictObject({
  id: LocalId,
  kind: PartKind,
  label: localized(TEXT_SHORT),
  start: z.iso.datetime({ offset: true }),
  end: z.iso.datetime({ offset: true }).optional(),
  venue: Venue,
  note: localized(TEXT_MEDIUM).optional(),
})
export type Part = z.infer<typeof Part>

export const Contact = z.strictObject({
  label: localized(TEXT_SHORT),
  phone: Phone.optional(),
  telegram: TelegramUsername.optional(),
})
export type Contact = z.infer<typeof Contact>

export const RsvpConfig = z.strictObject({
  enabled: z.boolean(),
  deadline: z.iso.date().optional(),
  maxParty: z.number().int().min(1).max(20),
  perPart: z.boolean(),
  askPhone: z.boolean(),
})
export type RsvpConfig = z.infer<typeof RsvpConfig>

export const Event = z.strictObject({
  title: localized(TEXT_SHORT),
  timeZone: z.literal('Asia/Tashkent'),
  people: z.array(Person).min(1).max(MAX_PEOPLE),
  hosts: z.array(Host).max(MAX_HOSTS).optional(),
  parts: z.array(Part).min(1).max(MAX_PARTS),
  contacts: z.array(Contact).max(MAX_CONTACTS).optional(),
  rsvp: RsvpConfig,
})
export type Event = z.infer<typeof Event>
