import type { WeightUnit } from '../types/settings'

// Loads are stored in kilograms and shown in the user's unit. The pound is defined as exactly
// this many kilograms (international yard and pound agreement, 1959).
export const KILOGRAMS_PER_POUND = 0.45359237

// At most two decimals with trailing zeros dropped, no thousands separator, and no minus sign on
// zero. Intl rounds a half away from zero (its default rounding mode, halfExpand) on the
// number's decimal form, where rounding value * 100 would first meet the binary product's error
// and round some halves down.
const weightFormat = new Intl.NumberFormat('en-US', {
  maximumFractionDigits: 2,
  useGrouping: false,
  signDisplay: 'negative',
})

// Converts a load in kilograms to the given unit.
export function fromKilograms(kilograms: number, unit: WeightUnit): number {
  return unit === 'lb' ? kilograms / KILOGRAMS_PER_POUND : kilograms
}

// Converts a load in the given unit to kilograms.
export function toKilograms(value: number, unit: WeightUnit): number {
  return unit === 'lb' ? value * KILOGRAMS_PER_POUND : value
}

// Formats a load in kilograms for display in the given unit, such as "44.09 lb". Throws a
// RangeError when the converted value is not finite, rather than showing "NaN kg".
export function formatWeight(kilograms: number, unit: WeightUnit): string {
  const value = fromKilograms(kilograms, unit)
  if (!Number.isFinite(value)) {
    throw new RangeError(`Cannot format a weight that is not finite: ${kilograms}`)
  }
  return `${weightFormat.format(value)} ${unit}`
}
