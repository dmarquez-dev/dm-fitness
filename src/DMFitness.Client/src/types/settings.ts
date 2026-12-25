// The client's only declaration of the weight units, in display order. Values are the exact
// strings the API sends and accepts.
export const WEIGHT_UNITS = ['kg', 'lb'] as const

export type WeightUnit = (typeof WEIGHT_UNITS)[number]

// The body GET /api/settings and PUT /api/settings answer.
export type UserSettings = { weightUnit: WeightUnit }

// The body PUT /api/settings sends.
export type UserSettingsInput = { weightUnit: WeightUnit }
