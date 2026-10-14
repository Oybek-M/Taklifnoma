/**
 * Restricts `value` to the inclusive range [min, max].
 * Throws a RangeError when `min` is greater than `max`.
 */
export function clamp(value: number, min: number, max: number): number {
  if (min > max) {
    throw new RangeError(`clamp: min (${min}) must not be greater than max (${max})`)
  }
  return Math.min(Math.max(value, min), max)
}
