import * as fs from 'node:fs'
import * as path from 'node:path'
import { compileStyle, parse } from 'vue/compiler-sfc'
import { describe, expect, it } from 'vitest'

describe('SectionShell style scoping regression test', () => {
  it('does not produce a scoped rule targeting .tk-root.tk-js directly', () => {
    const sfcPath = path.resolve(__dirname, '../src/render/SectionShell.vue')
    const source = fs.readFileSync(sfcPath, 'utf8')
    const { descriptor } = parse(source)

    expect(descriptor.styles.length).toBeGreaterThan(0)

    for (const styleBlock of descriptor.styles) {
      const compiled = compileStyle({
        source: styleBlock.content,
        filename: 'SectionShell.vue',
        id: 'data-v-test',
        scoped: styleBlock.scoped,
      })

      expect(compiled.errors).toHaveLength(0)

      // Assert that no rule in scoped output compiles to literally ".tk-root.tk-js"
      const css = compiled.code
      expect(css).not.toMatch(/\.tk-root\.tk-js\s*\{[^}]*opacity:\s*0/i)
      expect(css).not.toMatch(/^\.tk-root\.tk-js\s*\{/m)

      if (!styleBlock.scoped) {
        // Assert the non-scoped style block contains the proper compound animation selector
        expect(css).toContain('.tk-root.tk-js .tk-anim-fade:not(.tk-in)')
        expect(css).toContain('.tk-root.tk-js .tk-anim-fade-up:not(.tk-in)')
        expect(css).toContain('.tk-root.tk-js .tk-anim-zoom:not(.tk-in)')
      }
    }
  })
})
