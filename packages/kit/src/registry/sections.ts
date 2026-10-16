import type {
  InvitationDocument,
  SectionType,
} from '../schema/index.js'
import {
  BismillahSectionVariants,
  ContactsSectionVariants,
  CountdownSectionVariants,
  FamiliesSectionVariants,
  FooterSectionVariants,
  GallerySectionVariants,
  HeroSectionVariants,
  InvitationTextSectionVariants,
  ProgramSectionVariants,
  RsvpSectionVariants,
  SECTION_LIMITS,
  ShareSectionVariants,
  VenueSectionVariants,
  WishesSectionVariants,
} from '../schema/index.js'
import { createSectionId } from './id.js'
import { defineSection, type SectionDefinition } from './types.js'

export const heroDefinition = defineSection({
  type: 'hero',
  label: {
    'uz-Latn': 'Asosiy ekran',
    'uz-Cyrl': 'Асосий экран',
    'ru': 'Главный экран',
    'en': 'Hero',
  },
  icon: 'i-lucide-sparkles',
  category: 'intro',
  limit: SECTION_LIMITS.hero,
  variants: HeroSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
      bindingsHint: true,
    },
    {
      key: 'subtitle',
      type: 'localized-text',
      label: { 'uz-Latn': 'Kichik sarlavha', 'uz-Cyrl': 'Кичик сарлавҳа', 'ru': 'Подзаголовок', 'en': 'Subtitle' },
      bindingsHint: true,
    },
    {
      key: 'photo',
      type: 'image',
      label: { 'uz-Latn': 'Rasm', 'uz-Cyrl': 'Расм', 'ru': 'Фотография', 'en': 'Photo' },
    },
    {
      key: 'partId',
      type: 'part-picker',
      label: { 'uz-Latn': 'Marosim qismi', 'uz-Cyrl': 'Маросим қисми', 'ru': 'Часть события', 'en': 'Event part' },
    },
    {
      key: 'showDate',
      type: 'switch',
      label: { 'uz-Latn': 'Sanani ko\'rsatish', 'uz-Cyrl': 'Санани кўрсатиш', 'ru': 'Показывать дату', 'en': 'Show date' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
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
      showDate: true,
    },
  }),
  component: () => import('../sections/hero/SectionHero.vue').then(m => m.default),
})

export const bismillahDefinition = defineSection({
  type: 'bismillah',
  label: {
    'uz-Latn': 'Bismillah',
    'uz-Cyrl': 'Бисмиллаҳ',
    'ru': 'Бисмиллях',
    'en': 'Bismillah',
  },
  icon: 'i-lucide-scroll',
  category: 'intro',
  limit: SECTION_LIMITS.bismillah,
  variants: BismillahSectionVariants,
  fields: [
    {
      key: 'showTranslation',
      type: 'switch',
      label: { 'uz-Latn': 'Tarjimani ko\'rsatish', 'uz-Cyrl': 'Таржимани кўрсатиш', 'ru': 'Показывать перевод', 'en': 'Show translation' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'bismillah',
    variant: 'calligraphy',
    visible: true,
    style: {
      bg: { kind: 'token', token: 'surface' },
      pad: 'md',
      align: 'center',
      anim: 'fade',
      divider: 'none',
    },
    props: {
      showTranslation: true,
    },
  }),
  component: () => import('../sections/bismillah/SectionBismillah.vue').then(m => m.default),
})

export const invitationTextDefinition = defineSection({
  type: 'invitation-text',
  label: {
    'uz-Latn': 'Taklif matni',
    'uz-Cyrl': 'Таклиф матни',
    'ru': 'Текст приглашения',
    'en': 'Invitation text',
  },
  icon: 'i-lucide-mail',
  category: 'intro',
  limit: SECTION_LIMITS['invitation-text'],
  variants: InvitationTextSectionVariants,
  fields: [
    {
      key: 'greeting',
      type: 'localized-text',
      label: { 'uz-Latn': 'Salomlashish', 'uz-Cyrl': 'Саломлашиш', 'ru': 'Приветствие', 'en': 'Greeting' },
      bindingsHint: true,
    },
    {
      key: 'body',
      type: 'localized-textarea',
      label: { 'uz-Latn': 'Asosiy matn', 'uz-Cyrl': 'Асосий матн', 'ru': 'Основной текст', 'en': 'Main text' },
      bindingsHint: true,
    },
    {
      key: 'signature',
      type: 'localized-text',
      label: { 'uz-Latn': 'Imzo', 'uz-Cyrl': 'Имзо', 'ru': 'Подпись', 'en': 'Signature' },
      bindingsHint: true,
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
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
        'uz-Latn': 'Sizni {people.groom}ning to\'yi munosabati bilan {date} kuni beriladigan marosimga taklif etamiz. Tashrifingiz biz uchun katta sharafdir.',
        'uz-Cyrl': 'Сизни {people.groom}нинг тўйи муносабати билан {date} куни бериладиган маросимга таклиф этамиз. Ташрифингиз биз учун катта шарафдир.',
        'ru': 'Приглашаем вас на торжество по случаю бракосочетания {people.groom} и {people.bride}, которое состоится {date}. Будем рады видеть вас среди наших гостей.',
        'en': 'We cordially invite you to celebrate the wedding of {people.groom} and {people.bride} on {date}. Your presence will be our greatest pleasure.',
      },
      signature: {
        'uz-Latn': 'Hurmat bilan, {hosts.groom}',
        'uz-Cyrl': 'Ҳурмат билан, {hosts.groom}',
        'ru': 'С уважением, {hosts.groom}',
        'en': 'Sincerely, {hosts.groom}',
      },
    },
  }),
  component: () => import('../sections/invitation-text/SectionInvitationText.vue').then(m => m.default),
})

export const familiesDefinition = defineSection({
  type: 'families',
  label: {
    'uz-Latn': 'Oilalar',
    'uz-Cyrl': 'Оилалар',
    'ru': 'Семьи',
    'en': 'Families',
  },
  icon: 'i-lucide-users',
  category: 'event',
  limit: SECTION_LIMITS.families,
  variants: FamiliesSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'showMembers',
      type: 'switch',
      label: { 'uz-Latn': 'A\'zolarni ko\'rsatish', 'uz-Cyrl': 'Аъзоларни кўрсатиш', 'ru': 'Показывать членов семьи', 'en': 'Show members' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'families',
    variant: 'columns',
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
        'uz-Latn': 'Qudalar',
        'uz-Cyrl': 'Қудалар',
        'ru': 'Семьи',
        'en': 'Families',
      },
      showMembers: true,
    },
  }),
  component: () => import('../sections/families/SectionFamilies.vue').then(m => m.default),
})

export const countdownDefinition = defineSection({
  type: 'countdown',
  label: {
    'uz-Latn': 'Orqaga hisoblash',
    'uz-Cyrl': 'Орқага ҳисоблаш',
    'ru': 'Обратный отсчет',
    'en': 'Countdown',
  },
  icon: 'i-lucide-clock',
  category: 'event',
  limit: SECTION_LIMITS.countdown,
  variants: CountdownSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'partId',
      type: 'part-picker',
      label: { 'uz-Latn': 'Marosim qismi', 'uz-Cyrl': 'Маросим қисми', 'ru': 'Часть события', 'en': 'Event part' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'countdown',
    variant: 'boxes',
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
        'uz-Latn': 'To\'ygacha qoldi',
        'uz-Cyrl': 'Тўйгача қолди',
        'ru': 'До торжества осталось',
        'en': 'Countdown',
      },
    },
  }),
  component: () => import('../sections/countdown/SectionCountdown.vue').then(m => m.default),
})

export const programDefinition = defineSection({
  type: 'program',
  label: {
    'uz-Latn': 'Dastur',
    'uz-Cyrl': 'Дастур',
    'ru': 'Программа',
    'en': 'Program',
  },
  icon: 'i-lucide-calendar-days',
  category: 'event',
  limit: SECTION_LIMITS.program,
  variants: ProgramSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'partIds',
      type: 'part-multiselect',
      label: { 'uz-Latn': 'Tanlangan qismlar', 'uz-Cyrl': 'Танланган қисмлар', 'ru': 'Выбранные части', 'en': 'Selected parts' },
    },
    {
      key: 'showVenue',
      type: 'switch',
      label: { 'uz-Latn': 'Manzilni ko\'rsatish', 'uz-Cyrl': 'Манзилни кўрсатиш', 'ru': 'Показывать место', 'en': 'Show venue' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'program',
    variant: 'timeline',
    visible: true,
    style: {
      bg: { kind: 'token', token: 'bg' },
      pad: 'lg',
      align: 'center',
      anim: 'fade',
      divider: 'line',
    },
    props: {
      title: {
        'uz-Latn': 'Dastur',
        'uz-Cyrl': 'Дастур',
        'ru': 'Программа',
        'en': 'Program',
      },
      showVenue: true,
    },
  }),
  component: () => import('../sections/program/SectionProgram.vue').then(m => m.default),
})

export const venueDefinition = defineSection({
  type: 'venue',
  label: {
    'uz-Latn': 'Manzil',
    'uz-Cyrl': 'Манзил',
    'ru': 'Место проведения',
    'en': 'Venue',
  },
  icon: 'i-lucide-map-pin',
  category: 'event',
  limit: SECTION_LIMITS.venue,
  variants: VenueSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'partIds',
      type: 'part-multiselect',
      label: { 'uz-Latn': 'Tanlangan qismlar', 'uz-Cyrl': 'Танланган қисмлар', 'ru': 'Выбранные части', 'en': 'Selected parts' },
    },
    {
      key: 'showMapButtons',
      type: 'switch',
      label: { 'uz-Latn': 'Xarita tugmalari', 'uz-Cyrl': 'Харита тугмалари', 'ru': 'Кнопки карт', 'en': 'Map buttons' },
    },
    {
      key: 'showCalendarButton',
      type: 'switch',
      label: { 'uz-Latn': 'Taqvim tugmasi', 'uz-Cyrl': 'Тақвим тугмаси', 'ru': 'Кнопка календаря', 'en': 'Calendar button' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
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
      title: {
        'uz-Latn': 'Manzil',
        'uz-Cyrl': 'Манзил',
        'ru': 'Место проведения',
        'en': 'Venue',
      },
      showMapButtons: true,
      showCalendarButton: true,
    },
  }),
  component: () => import('../sections/venue/SectionVenue.vue').then(m => m.default),
})

export const galleryDefinition = defineSection({
  type: 'gallery',
  label: {
    'uz-Latn': 'Fotolavhalar',
    'uz-Cyrl': 'Фотолавҳалар',
    'ru': 'Фотогалерея',
    'en': 'Gallery',
  },
  icon: 'i-lucide-images',
  category: 'interactive',
  limit: SECTION_LIMITS.gallery,
  variants: GallerySectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'images',
      type: 'image-list',
      label: { 'uz-Latn': 'Rasmlar', 'uz-Cyrl': 'Расмлар', 'ru': 'Фотографии', 'en': 'Images' },
    },
    {
      key: 'lightbox',
      type: 'switch',
      label: { 'uz-Latn': 'Katta o\'lchamda ochish', 'uz-Cyrl': 'Катта ўлчамда очиш', 'ru': 'Увеличение фото', 'en': 'Lightbox' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'gallery',
    variant: 'grid',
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
        'uz-Latn': 'Fotolavhalar',
        'uz-Cyrl': 'Фотолавҳалар',
        'ru': 'Фотогалерея',
        'en': 'Gallery',
      },
      images: [
        { assetId: 'a0000000-0000-4000-8000-000000000011' },
        { assetId: 'a0000000-0000-4000-8000-000000000012' },
        { assetId: 'a0000000-0000-4000-8000-000000000013' },
      ],
      lightbox: true,
    },
  }),
  component: () => import('../sections/SectionPlaceholder.vue').then(m => m.default),
})

export const rsvpDefinition = defineSection({
  type: 'rsvp',
  label: {
    'uz-Latn': 'Tashrifni tasdiqlash',
    'uz-Cyrl': 'Ташрифни тасдиқлаш',
    'ru': 'Подтверждение присутствия',
    'en': 'RSVP',
  },
  icon: 'i-lucide-clipboard-check',
  category: 'interactive',
  limit: SECTION_LIMITS.rsvp,
  variants: RsvpSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'note',
      type: 'localized-text',
      label: { 'uz-Latn': 'Izoh', 'uz-Cyrl': 'Изоҳ', 'ru': 'Примечание', 'en': 'Note' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'rsvp',
    variant: 'form',
    visible: true,
    style: {
      bg: { kind: 'token', token: 'surface' },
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
    },
  }),
  component: () => import('../sections/SectionPlaceholder.vue').then(m => m.default),
})

export const wishesDefinition = defineSection({
  type: 'wishes',
  label: {
    'uz-Latn': 'Tilaklar',
    'uz-Cyrl': 'Тилаклар',
    'ru': 'Пожелания',
    'en': 'Wishes',
  },
  icon: 'i-lucide-message-square-heart',
  category: 'interactive',
  limit: SECTION_LIMITS.wishes,
  variants: WishesSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'moderation',
      type: 'select',
      label: { 'uz-Latn': 'Moderatsiya', 'uz-Cyrl': 'Модерация', 'ru': 'Модерация', 'en': 'Moderation' },
      options: [
        {
          value: 'post',
          label: { 'uz-Latn': 'Keyin tekshirish', 'uz-Cyrl': 'Кейин текшириш', 'ru': 'Постмодерация', 'en': 'Post-moderation' },
        },
        {
          value: 'pre',
          label: { 'uz-Latn': 'Oldindan tekshirish', 'uz-Cyrl': 'Олдиндан текшириш', 'ru': 'Премодерация', 'en': 'Pre-moderation' },
        },
      ],
    },
    {
      key: 'allowPrivate',
      type: 'switch',
      label: { 'uz-Latn': 'Yashirin tilaklarga ruxsat', 'uz-Cyrl': 'Яширин тилакларга рухсат', 'ru': 'Личные пожелания', 'en': 'Allow private' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'wishes',
    variant: 'wall',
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
        'uz-Latn': 'Ezgu tilaklar',
        'uz-Cyrl': 'Эзгу тилаклар',
        'ru': 'Пожелания',
        'en': 'Wishes',
      },
      moderation: 'post',
      allowPrivate: true,
    },
  }),
  component: () => import('../sections/SectionPlaceholder.vue').then(m => m.default),
})

export const contactsDefinition = defineSection({
  type: 'contacts',
  label: {
    'uz-Latn': 'Bog\'lanish',
    'uz-Cyrl': 'Боғланиш',
    'ru': 'Контакты',
    'en': 'Contacts',
  },
  icon: 'i-lucide-phone',
  category: 'closing',
  limit: SECTION_LIMITS.contacts,
  variants: ContactsSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'contacts',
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
        'uz-Latn': 'Bog\'lanish',
        'uz-Cyrl': 'Боғланиш',
        'ru': 'Контакты',
        'en': 'Contacts',
      },
    },
  }),
  component: () => import('../sections/contacts/SectionContacts.vue').then(m => m.default),
})

export const shareDefinition = defineSection({
  type: 'share',
  label: {
    'uz-Latn': 'Ulashish',
    'uz-Cyrl': 'Улашиш',
    'ru': 'Поделиться',
    'en': 'Share',
  },
  icon: 'i-lucide-share-2',
  category: 'closing',
  limit: SECTION_LIMITS.share,
  variants: ShareSectionVariants,
  fields: [
    {
      key: 'title',
      type: 'localized-text',
      label: { 'uz-Latn': 'Sarlavha', 'uz-Cyrl': 'Сарлавҳа', 'ru': 'Заголовок', 'en': 'Title' },
    },
    {
      key: 'channels',
      type: 'multiselect',
      label: { 'uz-Latn': 'Tarmoqlar', 'uz-Cyrl': 'Тармоқлар', 'ru': 'Каналы', 'en': 'Channels' },
      options: [
        { value: 'telegram', label: { 'uz-Latn': 'Telegram', 'uz-Cyrl': 'Telegram', 'ru': 'Telegram', 'en': 'Telegram' } },
        { value: 'whatsapp', label: { 'uz-Latn': 'WhatsApp', 'uz-Cyrl': 'WhatsApp', 'ru': 'WhatsApp', 'en': 'WhatsApp' } },
        { value: 'copy', label: { 'uz-Latn': 'Nusxa olish', 'uz-Cyrl': 'Нусха олиш', 'ru': 'Копировать', 'en': 'Copy link' } },
        { value: 'qr', label: { 'uz-Latn': 'QR kod', 'uz-Cyrl': 'QR код', 'ru': 'QR-код', 'en': 'QR code' } },
      ],
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
    type: 'share',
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
        'uz-Latn': 'Ulashish',
        'uz-Cyrl': 'Улашиш',
        'ru': 'Поделиться',
        'en': 'Share',
      },
      channels: ['telegram', 'whatsapp', 'copy', 'qr'],
    },
  }),
  component: () => import('../sections/share/SectionShare.vue').then(m => m.default),
})

export const footerDefinition = defineSection({
  type: 'footer',
  label: {
    'uz-Latn': 'Pastki qism',
    'uz-Cyrl': 'Пастки қисм',
    'ru': 'Подвал',
    'en': 'Footer',
  },
  icon: 'i-lucide-heart',
  category: 'closing',
  limit: SECTION_LIMITS.footer,
  variants: FooterSectionVariants,
  fields: [
    {
      key: 'text',
      type: 'localized-text',
      label: { 'uz-Latn': 'Matn', 'uz-Cyrl': 'Матн', 'ru': 'Текст', 'en': 'Text' },
    },
    {
      key: 'showBranding',
      type: 'switch',
      label: { 'uz-Latn': 'Brendni ko\'rsatish', 'uz-Cyrl': 'Брендни кўрсатиш', 'ru': 'Показывать брендинг', 'en': 'Show branding' },
    },
  ],
  styleOptions: ['bg', 'pad', 'align', 'anim', 'divider'],
  createDefault: (doc: InvitationDocument) => ({
    id: createSectionId(doc),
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
        'uz-Latn': 'Tashrifingizdan mamnunmiz!',
        'uz-Cyrl': 'Ташрифингиздан мамнунмиз!',
        'ru': 'Будем рады разделить этот день с вами!',
        'en': 'We look forward to seeing you!',
      },
      showBranding: true,
    },
  }),
  component: () => import('../sections/footer/SectionFooter.vue').then(m => m.default),
})

export const SECTION_REGISTRY: { [K in SectionType]: SectionDefinition<K> } = {
  'hero': heroDefinition,
  'bismillah': bismillahDefinition,
  'invitation-text': invitationTextDefinition,
  'families': familiesDefinition,
  'countdown': countdownDefinition,
  'program': programDefinition,
  'venue': venueDefinition,
  'gallery': galleryDefinition,
  'rsvp': rsvpDefinition,
  'wishes': wishesDefinition,
  'contacts': contactsDefinition,
  'share': shareDefinition,
  'footer': footerDefinition,
}
