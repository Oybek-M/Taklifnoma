import type { Locale } from '../schema/index.js'

export interface UiStrings {
  coverButton: string
  musicToggle: string
  countdownDays: string
  countdownHours: string
  countdownMinutes: string
  countdownSeconds: string
  countdownDone: string
  mapYandex: string
  mapGoogle: string
  mapTwoGis: string
  addToCalendar: string
  address: string
  landmark: string
  shareTelegram: string
  shareWhatsApp: string
  shareCopy: string
  shareCopied: string
  shareQr: string
  qrClose: string
  branding: string
  hiddenBadge: string
  coverPreview: string
  bismillahTranslation: string

  // RSVP keys
  rsvpAttendingLabel: string
  rsvpYes: string
  rsvpMaybe: string
  rsvpNo: string
  rsvpName: string
  rsvpPartySize: string
  rsvpParts: string
  rsvpPhone: string
  rsvpNote: string
  rsvpSubmit: string
  rsvpSubmitting: string
  rsvpDeadline: string
  rsvpClosedTitle: string
  rsvpClosedText: string
  rsvpSubmittedTitle: string
  rsvpSubmittedText: string
  rsvpChangeAnswer: string

  // Wishes keys
  wishesTitle: string
  wishesName: string
  wishesMessage: string
  wishesPrivate: string
  wishesSubmit: string
  wishesSubmitting: string
  wishesPendingNote: string
  wishesLoadMore: string
  wishesLoading: string
  wishesEmpty: string

  // Common & Errors
  previewModeNotice: string
  errorRsvpClosed: string
  errorRsvpPartyTooLarge: string
  errorRateLimit: string
  errorNetwork: string
  errorRequiredName: string
  errorRequiredMessage: string
}

export const UI_STRINGS: Record<Locale, UiStrings> = {
  'uz-Latn': {
    coverButton: 'Taklifnomani ochish',
    musicToggle: 'Musiqani yoqish yoki toʻxtatish',
    countdownDays: 'kun',
    countdownHours: 'soat',
    countdownMinutes: 'daqiqa',
    countdownSeconds: 'soniya',
    countdownDone: 'Marosim boshlandi',
    mapYandex: 'Yandex Xarita',
    mapGoogle: 'Google Xarita',
    mapTwoGis: '2GIS',
    addToCalendar: 'Taqvimga qoʻshish',
    address: 'Manzil',
    landmark: 'Moʻljal',
    shareTelegram: 'Telegram',
    shareWhatsApp: 'WhatsApp',
    shareCopy: 'Havoladan nusxa olish',
    shareCopied: 'Nusxalandi!',
    shareQr: 'QR kod',
    qrClose: 'Yopish',
    branding: 'Taklifnoma bilan yaratildi',
    hiddenBadge: 'Yashirin boʻlim',
    coverPreview: 'Muqova (preview)',
    bismillahTranslation: 'Mehribon va rahmli Alloh nomi bilan',

    rsvpAttendingLabel: 'Tadbirda ishtirok etasizmi?',
    rsvpYes: 'Albatta boraman',
    rsvpMaybe: 'Bora olmasligim mumkin',
    rsvpNo: 'Afsuski, bora olmayman',
    rsvpName: 'Ismingiz va familiyangiz',
    rsvpPartySize: 'Mehmonlar soni',
    rsvpParts: 'Qaysi qismlarda ishtirok etasiz?',
    rsvpPhone: 'Telefon raqamingiz',
    rsvpNote: 'Mezbonlarga izoh yoki tilak',
    rsvpSubmit: 'Javobni yuborish',
    rsvpSubmitting: 'Yuborilmoqda...',
    rsvpDeadline: '{date}gacha javob bering',
    rsvpClosedTitle: 'Qabul yakunlangan',
    rsvpClosedText: 'Afsuski, javob berish muddati tugagan.',
    rsvpSubmittedTitle: 'Javobingiz qabul qilindi!',
    rsvpSubmittedText: 'Tashrifingizni intizorlik bilan kutamiz.',
    rsvpChangeAnswer: 'Javobni oʻzgartirish',

    wishesTitle: 'Ezgu tilaklar',
    wishesName: 'Ismingiz',
    wishesMessage: 'Tilagingiz',
    wishesPrivate: 'Faqat mezbonlar uchun (maxfiy)',
    wishesSubmit: 'Tilak yuborish',
    wishesSubmitting: 'Yuborilmoqda...',
    wishesPendingNote: 'Tilagingiz tasdiqlangandan soʻng koʻrinadi',
    wishesLoadMore: 'Yana koʻrsatish',
    wishesLoading: 'Yuklanmoqda...',
    wishesEmpty: 'Hozircha tilaklar yoʻq. Birinchi boʻlib tilak bildiring!',

    previewModeNotice: 'Koʻrib chiqish rejimi — yuborilmaydi',
    errorRsvpClosed: 'Javob berish muddati tugagan',
    errorRsvpPartyTooLarge: 'Mehmonlar soni ruxsat etilgan limitdan koʻp',
    errorRateLimit: 'Iltimos, biroz kutib qayta urinib koʻring',
    errorNetwork: 'Tarmoqda xatolik yuz berdi. Qayta urinib koʻring',
    errorRequiredName: 'Iltimos, ismingizni kiriting',
    errorRequiredMessage: 'Iltimos, tilagingiz matnini kiriting',
  },
  'uz-Cyrl': {
    coverButton: 'Таклифномани очиш',
    musicToggle: 'Мусиқани ёқиш ёки тўхтатиш',
    countdownDays: 'кун',
    countdownHours: 'соат',
    countdownMinutes: 'дақиқа',
    countdownSeconds: 'сония',
    countdownDone: 'Маросим бошланди',
    mapYandex: 'Yandex Харита',
    mapGoogle: 'Google Харита',
    mapTwoGis: '2GIS',
    addToCalendar: 'Тақвимга қўшиш',
    address: 'Манзил',
    landmark: 'Мўлжал',
    shareTelegram: 'Telegram',
    shareWhatsApp: 'WhatsApp',
    shareCopy: 'Ҳаволадан нусха олиш',
    shareCopied: 'Нусхаланди!',
    shareQr: 'QR код',
    qrClose: 'Ёпиш',
    branding: 'Taklifnoma билан яратилди',
    hiddenBadge: 'Яширин бўлим',
    coverPreview: 'Муқова (preview)',
    bismillahTranslation: 'Меҳрибон ва раҳмли Аллоҳ номи билан',

    rsvpAttendingLabel: 'Тадбирда иштирок этасизми?',
    rsvpYes: 'Албатта бораман',
    rsvpMaybe: 'Бора олмаслигим мумкин',
    rsvpNo: 'Афсуски, бора олмайман',
    rsvpName: 'Исмингиз ва фамилиянгиз',
    rsvpPartySize: 'Меҳмонлар сони',
    rsvpParts: 'Қайси қисмларда иштирок этасиз?',
    rsvpPhone: 'Телефон рақамингиз',
    rsvpNote: 'Мезбонларга изоҳ ёки тилак',
    rsvpSubmit: 'Жавобни юбориш',
    rsvpSubmitting: 'Юборилмоқда...',
    rsvpDeadline: '{date}гача жавоб беринг',
    rsvpClosedTitle: 'Қабул якунланган',
    rsvpClosedText: 'Афсуски, жавоб бериш муддати тугаган.',
    rsvpSubmittedTitle: 'Жавобингиз қабул қилинди!',
    rsvpSubmittedText: 'Ташрифингизни интизорлик билан кутамиз.',
    rsvpChangeAnswer: 'Жавобни ўзгартириш',

    wishesTitle: 'Эзгу тилаклар',
    wishesName: 'Исмингиз',
    wishesMessage: 'Тилагингиз',
    wishesPrivate: 'Фақат мезбонлар учун (махфий)',
    wishesSubmit: 'Тилак юбориш',
    wishesSubmitting: 'Юборилмоқда...',
    wishesPendingNote: 'Тилагингиз тасдиқлангандан сўнг кўринади',
    wishesLoadMore: 'Яна кўрсатиш',
    wishesLoading: 'Юкланмоқда...',
    wishesEmpty: 'Ҳозирча тилаклар йўқ. Биринчи бўлиб тилак билдиринг!',

    previewModeNotice: 'Кўриб чиқиш режими — юборилмайди',
    errorRsvpClosed: 'Жавоб бериш муддати тугаган',
    errorRsvpPartyTooLarge: 'Меҳмонлар сони рухсат этилган лимитдан кўп',
    errorRateLimit: 'Илтимос, бироз кутиб қайта уриниб кўринг',
    errorNetwork: 'Тармоқда хатолик юз берди. Қайта уриниб кўринг',
    errorRequiredName: 'Илтимос, исмингизни киритинг',
    errorRequiredMessage: 'Илтимос, тилагингиз матнини киритинг',
  },
  'ru': {
    coverButton: 'Открыть приглашение',
    musicToggle: 'Включить или выключить музыку',
    countdownDays: 'дней',
    countdownHours: 'часов',
    countdownMinutes: 'минут',
    countdownSeconds: 'секунд',
    countdownDone: 'Торжество началось',
    mapYandex: 'Яндекс Карты',
    mapGoogle: 'Google Карты',
    mapTwoGis: '2ГИС',
    addToCalendar: 'В календарь',
    address: 'Адрес',
    landmark: 'Ориентир',
    shareTelegram: 'Telegram',
    shareWhatsApp: 'WhatsApp',
    shareCopy: 'Скопировать ссылку',
    shareCopied: 'Скопировано!',
    shareQr: 'QR-код',
    qrClose: 'Закрыть',
    branding: 'Создано с помощью Taklifnoma',
    hiddenBadge: 'Скрытый раздел',
    coverPreview: 'Обложка (preview)',
    bismillahTranslation: 'Во имя Аллаха, Милостивого, Милосердного',

    rsvpAttendingLabel: 'Сможете ли вы присутствовать?',
    rsvpYes: 'С радостью приду',
    rsvpMaybe: 'Возможно приду',
    rsvpNo: 'К сожалению, не смогу',
    rsvpName: 'Ваше имя и фамилия',
    rsvpPartySize: 'Количество гостей',
    rsvpParts: 'В каких частях программы будете?',
    rsvpPhone: 'Номер телефона',
    rsvpNote: 'Комментарий или пожелание',
    rsvpSubmit: 'Отправить ответ',
    rsvpSubmitting: 'Отправка...',
    rsvpDeadline: 'Пожалуйста, ответьте до {date}',
    rsvpClosedTitle: 'Приём ответов завершён',
    rsvpClosedText: 'К сожалению, срок подтверждения присутствия истёк.',
    rsvpSubmittedTitle: 'Ваш ответ принят!',
    rsvpSubmittedText: 'Будем искренне рады видеть вас.',
    rsvpChangeAnswer: 'Изменить ответ',

    wishesTitle: 'Тёплые пожелания',
    wishesName: 'Ваше имя',
    wishesMessage: 'Ваше пожелание',
    wishesPrivate: 'Только для хозяев торжества',
    wishesSubmit: 'Отправить пожелание',
    wishesSubmitting: 'Отправка...',
    wishesPendingNote: 'Пожелание появится после проверки',
    wishesLoadMore: 'Показать ещё',
    wishesLoading: 'Загрузка...',
    wishesEmpty: 'Пока нет пожеланий. Будьте первыми!',

    previewModeNotice: 'Режим предпросмотра — отправка отключена',
    errorRsvpClosed: 'Срок подтверждения присутствия истёк',
    errorRsvpPartyTooLarge: 'Количество гостей превышает допустимый лимит',
    errorRateLimit: 'Слишком много запросов. Пожалуйста, подождите немного',
    errorNetwork: 'Ошибка сети. Пожалуйста, попробуйте снова',
    errorRequiredName: 'Пожалуйста, введите ваше имя',
    errorRequiredMessage: 'Пожалуйста, введите текст пожелания',
  },
  'en': {
    coverButton: 'Open invitation',
    musicToggle: 'Toggle music',
    countdownDays: 'days',
    countdownHours: 'hours',
    countdownMinutes: 'mins',
    countdownSeconds: 'secs',
    countdownDone: 'The event has started',
    mapYandex: 'Yandex Maps',
    mapGoogle: 'Google Maps',
    mapTwoGis: '2GIS',
    addToCalendar: 'Add to calendar',
    address: 'Address',
    landmark: 'Landmark',
    shareTelegram: 'Telegram',
    shareWhatsApp: 'WhatsApp',
    shareCopy: 'Copy link',
    shareCopied: 'Copied!',
    shareQr: 'QR code',
    qrClose: 'Close',
    branding: 'Created with Taklifnoma',
    hiddenBadge: 'Hidden section',
    coverPreview: 'Cover preview',
    bismillahTranslation: 'In the name of Allah, the Most Gracious, the Most Merciful',

    rsvpAttendingLabel: 'Will you attend?',
    rsvpYes: 'Will definitely attend',
    rsvpMaybe: 'Might attend',
    rsvpNo: 'Unable to attend',
    rsvpName: 'Your name',
    rsvpPartySize: 'Number of guests',
    rsvpParts: 'Which parts will you attend?',
    rsvpPhone: 'Phone number',
    rsvpNote: 'Note or comments',
    rsvpSubmit: 'Submit RSVP',
    rsvpSubmitting: 'Submitting...',
    rsvpDeadline: 'Please respond by {date}',
    rsvpClosedTitle: 'RSVP is closed',
    rsvpClosedText: 'Unfortunately, the response deadline has passed.',
    rsvpSubmittedTitle: 'Your response was recorded!',
    rsvpSubmittedText: 'We look forward to seeing you.',
    rsvpChangeAnswer: 'Change response',

    wishesTitle: 'Best wishes',
    wishesName: 'Your name',
    wishesMessage: 'Your wish',
    wishesPrivate: 'Only for the hosts (private)',
    wishesSubmit: 'Send wish',
    wishesSubmitting: 'Sending...',
    wishesPendingNote: 'Your wish will appear after approval',
    wishesLoadMore: 'Load more',
    wishesLoading: 'Loading...',
    wishesEmpty: 'No wishes yet. Be the first to leave one!',

    previewModeNotice: 'Preview mode — submissions disabled',
    errorRsvpClosed: 'RSVP deadline has passed',
    errorRsvpPartyTooLarge: 'Party size exceeds the allowed limit',
    errorRateLimit: 'Too many requests. Please wait a moment and try again',
    errorNetwork: 'Network error. Please try again',
    errorRequiredName: 'Please enter your name',
    errorRequiredMessage: 'Please enter your wish message',
  },
}

export function getUiStrings(locale: Locale): UiStrings {
  return UI_STRINGS[locale] ?? UI_STRINGS['uz-Latn']
}
