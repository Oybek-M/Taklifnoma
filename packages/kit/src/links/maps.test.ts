import { describe, expect, it } from 'vitest'
import type { Venue } from '../schema/index.js'
import { getMapLinks, YANDEX_MAPS_HOST } from './maps.js'

describe('getMapLinks', () => {
  it('YANDEX_MAPS_HOST is yandex.uz', () => {
    expect(YANDEX_MAPS_HOST).toBe('yandex.uz')
  })

  it('uses owner links when present', () => {
    const venue: Venue = {
      name: { 'uz-Latn': 'Restoran' },
      address: { 'uz-Latn': 'Kocha 1' },
      links: {
        yandex: 'https://yandex.uz/maps/custom-pin',
        google: 'https://maps.google.com/custom',
        twogis: 'https://2gis.uz/custom',
      },
    }

    const links = getMapLinks(venue)
    expect(links.yandexPin).toBe('https://yandex.uz/maps/custom-pin')
    expect(links.yandexRoute).toBe('https://yandex.uz/maps/custom-pin')
    expect(links.google).toBe('https://maps.google.com/custom')
    expect(links.twogisWeb).toBe('https://2gis.uz/custom')
    expect(links.twogisApp).toBeUndefined()
  })

  it('generates links from geo coordinates when owner links are omitted', () => {
    const venue: Venue = {
      name: { 'uz-Latn': 'Restoran' },
      address: { 'uz-Latn': 'Kocha 1' },
      geo: {
        lat: 41.2858,
        lon: 69.2036,
      },
    }

    const links = getMapLinks(venue)
    expect(links.yandexPin).toBe(
      'https://yandex.uz/maps/?pt=69.2036,41.2858&z=17&l=map',
    )
    expect(links.yandexRoute).toBe(
      'https://yandex.uz/maps/?rtext=~41.2858,69.2036&rtt=auto',
    )
    expect(links.google).toBe(
      'https://www.google.com/maps/dir/?api=1&destination=41.2858,69.2036',
    )
    expect(links.twogisApp).toBe(
      'dgis://2gis.ru/routeSearch/rsType/car/to/69.2036,41.2858',
    )
  })

  it('formats coordinates with at most 6 decimals and trims trailing zeros', () => {
    const venue: Venue = {
      name: { 'uz-Latn': 'Restoran' },
      address: { 'uz-Latn': 'Kocha 1' },
      geo: {
        lat: 40.7800001,
        lon: 69.12345678,
      },
    }

    const links = getMapLinks(venue)
    expect(links.google).toBe(
      'https://www.google.com/maps/dir/?api=1&destination=40.78,69.123457',
    )
  })

  it('returns empty object when neither links nor geo are provided', () => {
    const venue: Venue = {
      name: { 'uz-Latn': 'Restoran' },
      address: { 'uz-Latn': 'Kocha 1' },
    }

    expect(getMapLinks(venue)).toEqual({})
  })
})
