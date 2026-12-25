import { describe, expect, it } from 'vitest'

import { WEIGHT_UNITS } from '../types/settings'

import { formatWeight, fromKilograms, toKilograms } from './weight'

describe('fromKilograms', () => {
  it('returns 100 lb, to 9 decimal places, for 45.359237 kg', () => {
    expect(fromKilograms(45.359237, 'lb')).toBeCloseTo(100, 9)
  })

  it('returns 44.09245243697551 lb, to 9 decimal places, for 20 kg', () => {
    expect(fromKilograms(20, 'lb')).toBeCloseTo(44.09245243697551, 9)
  })

  it.each([0, 2.5, 102.5])('returns %s unchanged for kg', (kilograms) => {
    expect(fromKilograms(kilograms, 'kg')).toBe(kilograms)
  })
})

describe('toKilograms', () => {
  it('returns 45.359237 kg, to 9 decimal places, for 100 lb', () => {
    expect(toKilograms(100, 'lb')).toBeCloseTo(45.359237, 9)
  })

  it.each([0, 2.5, 102.5])('returns %s unchanged for kg', (value) => {
    expect(toKilograms(value, 'kg')).toBe(value)
  })
})

describe('fromKilograms then toKilograms', () => {
  const cases = WEIGHT_UNITS.flatMap((unit) =>
    [0, 1, 2.5, 20, 100, 102.5, 1000].map((kilograms) => [kilograms, unit] as const),
  )

  it.each(cases)('returns %s kg, to 9 decimal places, after a round trip through %s', (kilograms, unit) => {
    expect(toKilograms(fromKilograms(kilograms, unit), unit)).toBeCloseTo(kilograms, 9)
  })
})

describe('formatWeight', () => {
  it.each([
    [100, 'kg', '100 kg'],
    [1.25, 'kg', '1.25 kg'],
    [45.359237, 'lb', '100 lb'],
    [20, 'lb', '44.09 lb'],
    [1000, 'kg', '1000 kg'],
    [0, 'kg', '0 kg'],
    [-0, 'kg', '0 kg'],
    [1.005, 'kg', '1.01 kg'],
    [2.675, 'kg', '2.68 kg'],
  ] as const)('formats %s kg in %s as "%s"', (kilograms, unit, expected) => {
    expect(formatWeight(kilograms, unit)).toBe(expected)
  })

  it.each([NaN, Infinity, -Infinity])('throws a RangeError for %s kg', (kilograms) => {
    expect(() => formatWeight(kilograms, 'kg')).toThrow(RangeError)
  })
})
