import * as z from 'zod'
import { BismillahSection } from './bismillah.js'
import { ContactsSection } from './contacts.js'
import { CountdownSection } from './countdown.js'
import { FamiliesSection } from './families.js'
import { FooterSection } from './footer.js'
import { GallerySection } from './gallery.js'
import { HeroSection } from './hero.js'
import { InvitationTextSection } from './invitation-text.js'
import { ProgramSection } from './program.js'
import { RsvpSection } from './rsvp.js'
import { ShareSection } from './share.js'
import { VenueSection } from './venue.js'
import { WishesSection } from './wishes.js'

export * from './common.js'
export * from './bismillah.js'
export * from './contacts.js'
export * from './countdown.js'
export * from './families.js'
export * from './footer.js'
export * from './gallery.js'
export * from './hero.js'
export * from './invitation-text.js'
export * from './program.js'
export * from './rsvp.js'
export * from './share.js'
export * from './venue.js'
export * from './wishes.js'

export const SECTION_TYPES = [
  'hero',
  'bismillah',
  'invitation-text',
  'families',
  'countdown',
  'program',
  'venue',
  'gallery',
  'rsvp',
  'wishes',
  'contacts',
  'share',
  'footer',
] as const
export type SectionType = (typeof SECTION_TYPES)[number]

export const SECTION_LIMITS: Record<SectionType, number> = {
  'hero': 1,
  'bismillah': 1,
  'invitation-text': 3,
  'families': 1,
  'countdown': 1,
  'program': 2,
  'venue': 3,
  'gallery': 3,
  'rsvp': 1,
  'wishes': 1,
  'contacts': 1,
  'share': 1,
  'footer': 1,
}

export const Section = z.discriminatedUnion('type', [
  HeroSection,
  BismillahSection,
  InvitationTextSection,
  FamiliesSection,
  CountdownSection,
  ProgramSection,
  VenueSection,
  GallerySection,
  RsvpSection,
  WishesSection,
  ContactsSection,
  ShareSection,
  FooterSection,
])
export type Section = z.infer<typeof Section>
