import type { InvitationDocument } from '../schema/index.js'
import { createThemeFromPreset } from '../theme/presets.js'

export const SAMPLE_NAHOR: InvitationDocument = {
  schemaVersion: 1,
  kind: 'wedding',
  locales: ['uz-Latn', 'uz-Cyrl', 'ru', 'en'],
  defaultLocale: 'uz-Latn',
  theme: createThemeFromPreset('oltin-islimi')!,
  cover: {
    style: 'envelope',
    showGuestName: true,
    buttonText: {
      'uz-Latn': 'Taklifnomani ochish',
      'uz-Cyrl': 'Таклифномани очиш',
      'ru': 'Открыть приглашение',
      'en': 'Open invitation',
    },
  },
  music: {
    source: 'library',
    trackId: 'a0000000-0000-4000-8000-000000000001',
    startAt: 0,
    volume: 0.5,
    loop: true,
  },
  event: {
    title: {
      'uz-Latn': 'Anvar va Malikaning to\'y marosimi',
      'uz-Cyrl': 'Анвар ва Маликанинг тўй маросими',
      'ru': 'Свадебное торжество Анвара и Малики',
      'en': 'Wedding of Anvar & Malika',
    },
    timeZone: 'Asia/Tashkent',
    people: [
      {
        role: 'groom',
        name: {
          'uz-Latn': 'Anvar',
          'uz-Cyrl': 'Анвар',
          'ru': 'Анвар',
          'en': 'Anvar',
        },
      },
      {
        role: 'bride',
        name: {
          'uz-Latn': 'Malika',
          'uz-Cyrl': 'Малика',
          'ru': 'Малика',
          'en': 'Malika',
        },
      },
    ],
    hosts: [
      {
        side: 'groom',
        label: {
          'uz-Latn': 'Karimovlar xonadoni',
          'uz-Cyrl': 'Каримовлар хонадони',
          'ru': 'Семья Каримовых',
          'en': 'The Karimov family',
        },
        members: [
          {
            'uz-Latn': 'Akbar ota',
            'uz-Cyrl': 'Акбар ота',
            'ru': 'Акбар ота',
            'en': 'Akbar ota',
          },
        ],
      },
      {
        side: 'bride',
        label: {
          'uz-Latn': 'Rahimovlar xonadoni',
          'uz-Cyrl': 'Раҳимовлар хонадони',
          'ru': 'Семья Рахимовых',
          'en': 'The Rahimov family',
        },
      },
    ],
    parts: [
      {
        id: 'nahor',
        kind: 'nahor_oshi',
        label: {
          'uz-Latn': 'Nahorgi osh',
          'uz-Cyrl': 'Наҳорги ош',
          'ru': 'Утренний плов',
          'en': 'Morning Pilaf',
        },
        start: '2026-10-24T07:00:00+05:00',
        end: '2026-10-24T09:00:00+05:00',
        venue: {
          name: {
            'uz-Latn': 'Yakkasaroy to\'yxonasi',
            'uz-Cyrl': 'Яккасарой тўйхонаси',
            'ru': 'Ресторан Яккасарой',
            'en': 'Yakkasaroy Hall',
          },
          address: {
            'uz-Latn': 'Toshkent sh., Shota Rustaveli ko\'chasi, 12-uy',
            'uz-Cyrl': 'Тошкент ш., Шота Руставели кўчаси, 12-уй',
            'ru': 'г. Ташкент, ул. Шота Руставели, 12',
            'en': '12 Shota Rustaveli St, Tashkent',
          },
          landmark: {
            'uz-Latn': 'Mo\'ljal: Grand Mir mehmonxonasi ro\'parasi',
            'uz-Cyrl': 'Мўлжал: Grand Mir меҳмонхонаси рўпараси',
            'ru': 'Ориентир: напротив отеля Grand Mir',
            'en': 'Near Grand Mir Hotel',
          },
          geo: { lat: 41.285833, lon: 69.262778 },
          phone: '+998901234567',
        },
        note: {
          'uz-Latn': 'Erkaklar uchun dasturxon',
          'uz-Cyrl': 'Эркаклар учун дастурхон',
          'ru': 'Праздничный стол',
          'en': 'Traditional banquet',
        },
      },
    ],
    contacts: [
      {
        label: {
          'uz-Latn': 'Anvar (kuyov)',
          'uz-Cyrl': 'Анвар (куёв)',
          'ru': 'Анвар (жених)',
          'en': 'Anvar (groom)',
        },
        phone: '+998901112233',
        telegram: 'anvar_sample',
      },
    ],
    rsvp: {
      enabled: true,
      maxParty: 5,
      perPart: false,
      askPhone: true,
    },
  },
  sections: [
    {
      id: 's1',
      type: 'hero',
      variant: 'text-only',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'bg' },
        pad: 'lg',
        align: 'center',
        anim: 'fade',
        divider: 'ornament',
      },
      props: {
        title: {
          'uz-Latn': '{people.groom} & {people.bride}',
          'uz-Cyrl': '{people.groom} & {people.bride}',
          'ru': '{people.groom} и {people.bride}',
          'en': '{people.groom} & {people.bride}',
        },
        subtitle: {
          'uz-Latn': 'To\'y tantanasi',
          'uz-Cyrl': 'Тўй тантанаси',
          'ru': 'Свадебное торжество',
          'en': 'Wedding celebration',
        },
        partId: 'nahor',
        showDate: true,
      },
    },
    {
      id: 's2',
      type: 'invitation-text',
      variant: 'classic',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'surface' },
        pad: 'lg',
        align: 'center',
        anim: 'fade',
        divider: 'line',
      },
      props: {
        greeting: {
          'uz-Latn': 'Assalomu alaykum, {guest}!',
          'uz-Cyrl': 'Ассалому алайкум, {guest}!',
          'ru': 'Здравствуйте, {guest}!',
          'en': 'Dear {guest}!',
        },
        body: {
          'uz-Latn': 'Sizni farzandlarimiz Anvar va Malikaning to\'y munosabati bilan yoziladigan nahorgi osh dasturxoniga lutfan taklif etamiz. Tashrifingiz quvonchimizga quvonch bag\'ishlaydi.',
          'uz-Cyrl': 'Сизни фарзандларимиз Анвар ва Маликанинг тўй муносабати билан ёзиладиган наҳорги ош дастурхонига лутфан таклиф этамиз. Ташрифингиз қувончимизга қувонч бағишлайди.',
          'ru': 'С радостью приглашаем вас разделить с нами счастье создания новой семьи наших детей Анвара и Малики на праздничном утреннем плове.',
          'en': 'We warmly invite you to share our joy at the wedding celebration of our children Anvar and Malika.',
        },
        signature: {
          'uz-Latn': 'Hurmat bilan, Karimovlar va Rahimovlar oilasi',
          'uz-Cyrl': 'Ҳурмат билан, Каримовлар ва Раҳимовlar oilasi',
          'ru': 'С уважением, семьи Каримовых и Рахимовых',
          'en': 'With respect, the Karimov and Rahimov families',
        },
      },
    },
    {
      id: 's3',
      type: 'countdown',
      variant: 'boxes',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'bg' },
        pad: 'md',
        align: 'center',
        anim: 'fade-up',
        divider: 'none',
      },
      props: {
        partId: 'nahor',
        title: {
          'uz-Latn': 'Marosimgacha qoldi',
          'uz-Cyrl': 'Маросимгача қолди',
          'ru': 'До начала осталось',
          'en': 'Countdown to the event',
        },
      },
    },
    {
      id: 's4',
      type: 'venue',
      variant: 'card',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'surface' },
        pad: 'lg',
        align: 'center',
        anim: 'fade',
        divider: 'none',
      },
      props: {
        partIds: ['nahor'],
        showMapButtons: true,
        showCalendarButton: true,
      },
    },
    {
      id: 's5',
      type: 'rsvp',
      variant: 'form',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'bg' },
        pad: 'lg',
        align: 'center',
        anim: 'fade',
        divider: 'none',
      },
      props: {
        title: {
          'uz-Latn': 'Tashrifingizni tasdiqlang',
          'uz-Cyrl': 'Ташрифингизни тасдиқланг',
          'ru': 'Подтвердите присутствие',
          'en': 'RSVP',
        },
        note: {
          'uz-Latn': 'Iltimos, tashrifingizni oldindan ma\'lum qiling',
          'uz-Cyrl': 'Илтимос, ташрифингизни олдиндан маълум қилинг',
          'ru': 'Пожалуйста, подтвердите участие заранее',
          'en': 'Please let us know if you can attend',
        },
      },
    },
    {
      id: 's6',
      type: 'wishes',
      variant: 'wall',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'surface' },
        pad: 'md',
        align: 'center',
        anim: 'fade',
        divider: 'none',
      },
      props: {
        title: {
          'uz-Latn': 'Ezgu tilaklar',
          'uz-Cyrl': 'Эзгу тилаклар',
          'ru': 'Пожелания',
          'en': 'Wishes',
        },
        moderation: 'post',
        allowPrivate: true,
      },
    },
    {
      id: 's7',
      type: 'contacts',
      variant: 'buttons',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'bg' },
        pad: 'md',
        align: 'center',
        anim: 'fade',
        divider: 'none',
      },
      props: {
        title: {
          'uz-Latn': 'Savollar bo\'yicha',
          'uz-Cyrl': 'Саволлар бўйича',
          'ru': 'По вопросам',
          'en': 'Any questions',
        },
      },
    },
    {
      id: 's8',
      type: 'share',
      variant: 'buttons',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'surface' },
        pad: 'md',
        align: 'center',
        anim: 'fade',
        divider: 'none',
      },
      props: {
        title: {
          'uz-Latn': 'Taklifnomani ulashish',
          'uz-Cyrl': 'Таклифномани улашиш',
          'ru': 'Поделиться приглашением',
          'en': 'Share invitation',
        },
        channels: ['telegram', 'whatsapp', 'copy', 'qr'],
      },
    },
    {
      id: 's9',
      type: 'footer',
      variant: 'simple',
      visible: true,
      style: {
        bg: { kind: 'token', token: 'bg' },
        pad: 'lg',
        align: 'center',
        anim: 'fade',
        divider: 'none',
      },
      props: {
        text: {
          'uz-Latn': 'Sizni to\'yimizda ko\'rishdan behad mamnun bo\'lamiz!',
          'uz-Cyrl': 'Сизни тўйимизда кўришдан беҳад мамнун бўламиз!',
          'ru': 'Будем искренне рады видеть вас на нашем торжестве!',
          'en': 'We look forward to seeing you at our wedding!',
        },
        showBranding: true,
      },
    },
  ],
}

/**
 * Returns a copy of SAMPLE_NAHOR configured with the specified preset theme.
 */
export function samplesForPreset(presetId: string): InvitationDocument {
  const theme = createThemeFromPreset(presetId)
  if (!theme) {
    throw new Error(`Unknown preset: ${presetId}`)
  }
  return {
    ...structuredClone(SAMPLE_NAHOR),
    theme,
  }
}
