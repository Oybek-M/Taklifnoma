import { describe, expect, it } from 'vitest'
import { createTransliterator, cyrlToLatn, latnToCyrl } from './translit.js'

describe('Transliteration', () => {
  const bidirectionalPairs: [string, string][] = [
    ['Aziz', 'Азиз'],
    ['Malika', 'Малика'],
    ['Shohruh', 'Шоҳруҳ'],
    ['Gʻulom', 'Ғулом'],
    ['Oʻgʻiloy', 'Ўғилой'],
    ['Maʼmura', 'Маъмура'],
    ['Yelena', 'Елена'],
    ['Ergash', 'Эргаш'],
    ['Yoqubjon', 'Ёқубжон'],
    ['Yulduz', 'Юлдуз'],
    ['Yashnar', 'Яшнар'],
    ['Chorshanba', 'Чоршанба'],
    ['Nikoh toʻyi', 'Никоҳ тўйи'],
    ['Kechki toʻy', 'Кечки тўй'],
    ['Qiz oshi', 'Қиз оши'],
    ['Nahor oshi', 'Наҳор оши'],
    ['Andijon', 'Андижон'],
    ['Isʼhoq', 'Исҳоқ'],
    ['Moʻljal', 'Мўлжал'],
    ['Aliyevlar oilasi', 'Алиевлар оиласи'],
    ['Toshkent', 'Тошкент'],
    ['Fargʻona', 'Фарғона'],
    ['SHAVKAT', 'ШАВКАТ'],
    ['Yoʻldosh', 'Йўлдош'],
    ['Raʼno', 'Раъно'],
    ['Neʼmat', 'Неъмат'],
    ['Ulugʻbek', 'Улуғбек'],
    ['Eshonqul', 'Эшонқул'],
    ['Ilyos', 'Илёс'],
    ['Ziyoda', 'Зиёда'],
    ['Ahmad', 'Аҳмад'],
    ['Xurshida', 'Хуршида'],
    ['Mehmon', 'Меҳмон'],
    ['Shamsiyev', 'Шамсиев'],
    ['Oydin', 'Ойдин'],
    ['Saodat', 'Саодат'],
    ['Nikoh toʻyiga taklif qilamiz', 'Никоҳ тўйига таклиф қиламиз'],
  ]

  const oneWayPairs: [string, string][] = [
    ['G\'ulom', 'Ғулом'],
    ['O\'g\'iloy', 'Ўғилой'],
    ['Ma\'mura', 'Маъмура'],
    ['Ma’mura', 'Маъмура'],
    ['Maʻmura', 'Маъмура'],
    ['Nikoh to\'yi', 'Никоҳ тўйи'],
    ['Kechki to\'y', 'Кечки тўй'],
    ['Is\'hoq', 'Исҳоқ'],
    ['Mo\'ljal', 'Мўлжал'],
    ['Farg\'ona', 'Фарғона'],
    ['Yo\'ldosh', 'Йўлдош'],
    ['Ra\'no', 'Раъно'],
    ['Ne\'mat', 'Неъмат'],
    ['Ulug\'bek', 'Улуғбек'],
    ['Nikoh to\'yiga taklif qilamiz', 'Никоҳ тўйига таклиф қиламиз'],
    ['Şavkat', 'Шавкат'],
    ['Çorşanba', 'Чоршанба'],
    ['Öğiloy', 'Ўғилой'],
    ['Ğulom', 'Ғулом'],
  ]

  describe('Latin to Cyrillic', () => {
    for (const [latn, cyrl] of bidirectionalPairs) {
      it(`translates "${latn}" -> "${cyrl}"`, () => {
        expect(latnToCyrl(latn)).toBe(cyrl)
      })
    }

    for (const [latn, cyrl] of oneWayPairs) {
      it(`translates variant "${latn}" -> "${cyrl}"`, () => {
        expect(latnToCyrl(latn)).toBe(cyrl)
      })
    }
  })

  describe('Cyrillic to Latin', () => {
    for (const [latn, cyrl] of bidirectionalPairs) {
      it(`translates "${cyrl}" -> "${latn}"`, () => {
        expect(cyrlToLatn(cyrl)).toBe(latn)
      })
    }
  })

  describe('createTransliterator', () => {
    it('allows custom table overrides', () => {
      const custom = createTransliterator({
        singleLatnToCyrl: { a: 'A_CUSTOM' },
      })
      expect(custom.latnToCyrl('a')).toBe('A_CUSTOM')
    })
  })
})
