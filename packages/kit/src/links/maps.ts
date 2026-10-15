import type { Venue } from '../schema/index.js'

// verify on real devices; fallback yandex.ru
export const YANDEX_MAPS_HOST = 'yandex.uz'

export interface MapLinks {
  yandexPin?: string
  yandexRoute?: string
  google?: string
  twogisApp?: string
  twogisWeb?: string
}

export function formatCoord(coord: number): string {
  return Number(coord.toFixed(6)).toString()
}

/**
 * Returns map links for a venue.
 * Owner links take priority; otherwise generates links from geo coordinates.
 */
export function getMapLinks(venue: Venue): MapLinks {
  const links: MapLinks = {}
  const ownerLinks = venue.links
  const geo = venue.geo

  // Yandex
  if (ownerLinks?.yandex) {
    links.yandexPin = ownerLinks.yandex
    links.yandexRoute = ownerLinks.yandex
  }
  else if (geo) {
    const lat = formatCoord(geo.lat)
    const lon = formatCoord(geo.lon)
    links.yandexPin = `https://${YANDEX_MAPS_HOST}/maps/?pt=${lon},${lat}&z=17&l=map`
    links.yandexRoute = `https://${YANDEX_MAPS_HOST}/maps/?rtext=~${lat},${lon}&rtt=auto`
  }

  // Google
  if (ownerLinks?.google) {
    links.google = ownerLinks.google
  }
  else if (geo) {
    const lat = formatCoord(geo.lat)
    const lon = formatCoord(geo.lon)
    links.google = `https://www.google.com/maps/dir/?api=1&destination=${lat},${lon}`
  }

  // 2GIS
  if (ownerLinks?.twogis) {
    links.twogisWeb = ownerLinks.twogis
  }
  if (geo) {
    const lat = formatCoord(geo.lat)
    const lon = formatCoord(geo.lon)
    links.twogisApp = `dgis://2gis.ru/routeSearch/rsType/car/to/${lon},${lat}`
  }

  return links
}
