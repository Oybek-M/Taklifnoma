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
}

export const UI_STRINGS: Record<Locale, UiStrings> = {
  'uz-Latn': {
    coverButton: 'Taklifnomani ochish',
    musicToggle: 'Musiqani yoqish yoki to\'xtatish',
    countdownDays: 'kun',
    countdownHours: 'soat',
    countdownMinutes: 'daqiqa',
    countdownSeconds: 'soniya',
    countdownDone: 'Marosim boshlandi',
    mapYandex: 'Yandex Xarita',
    mapGoogle: 'Google Xarita',
    mapTwoGis: '2GIS',
    addToCalendar: 'Taqvimga qo\'shish',
    address: 'Manzil',
    landmark: 'Mo\'ljal',
    shareTelegram: 'Telegram',
    shareWhatsApp: 'WhatsApp',
    shareCopy: 'Havoladan nusxa olish',
    shareCopied: 'Nusxalandi!',
    shareQr: 'QR kod',
    qrClose: 'Yopish',
    branding: 'Taklifnoma bilan yaratildi',
    hiddenBadge: 'Yashirin bo\'lim',
    coverPreview: 'Muqova (preview)',
    bismillahTranslation: 'Mehribon va rahmli Alloh nomi bilan',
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
  },
}

export function getUiStrings(locale: Locale): UiStrings {
  return UI_STRINGS[locale] ?? UI_STRINGS['uz-Latn']
}
