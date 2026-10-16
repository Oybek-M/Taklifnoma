import { describe, expect, it } from 'vitest'
import { validateDocument } from '../src/document/validate.js'
import { SECTION_REGISTRY } from '../src/registry/sections.js'
import { SAMPLE_NAHOR } from '../src/samples/nahor.js'
import { type InvitationDocument, Section, SECTION_TYPES } from '../src/schema/index.js'
import { getValidateContext } from '../src/theme/known.js'

describe('section registry', () => {
  it('covers all 13 SECTION_TYPES', () => {
    expect(Object.keys(SECTION_REGISTRY).sort()).toEqual([...SECTION_TYPES].sort())
  })

  for (const type of SECTION_TYPES) {
    describe(type, () => {
      const def = SECTION_REGISTRY[type]

      it('has valid metadata and localized labels', () => {
        expect(def.type).toBe(type)
        expect(def.icon.startsWith('i-')).toBe(true)
        expect(['intro', 'event', 'interactive', 'closing']).toContain(def.category)
        expect(def.limit).toBeGreaterThan(0)
        expect(def.variants.length).toBeGreaterThan(0)
        expect(def.styleOptions.length).toBeGreaterThan(0)

        for (const loc of ['uz-Latn', 'uz-Cyrl', 'ru', 'en'] as const) {
          expect(def.label[loc]?.length).toBeGreaterThan(0)
        }
      })

      it('createDefault produces a schema-valid section', () => {
        const section = def.createDefault(SAMPLE_NAHOR)
        expect(section.type).toBe(type)
        expect(section.id).toBeDefined()
        const parseRes = Section.safeParse(section)
        expect(parseRes.success, JSON.stringify(parseRes.error)).toBe(true)
      })

      it('adding default section keeps document valid unless at limit', () => {
        const section = def.createDefault(SAMPLE_NAHOR)
        const currentCount = SAMPLE_NAHOR.sections.filter(s => s.type === type).length

        if (currentCount < def.limit) {
          const docWithSection: InvitationDocument = {
            ...SAMPLE_NAHOR,
            sections: [...SAMPLE_NAHOR.sections, section],
          }
          const res = validateDocument(docWithSection, getValidateContext())
          expect(res.ok, JSON.stringify(res.issues)).toBe(true)
        }
      })
    })
  }
})
