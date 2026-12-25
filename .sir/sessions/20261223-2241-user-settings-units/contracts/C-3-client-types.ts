// frozen: 20261223-2241-user-settings-units, Gate 2
//
// Client declarations T4 ships in src/DMFitness.Client/src/types/settings.ts, which T5 and T6
// import from that file (never from this contract). Declarations only. The HTTP shapes behind
// them are C-1.

// The client's only declaration of the weight units, in display order. Values are the exact
// strings the API sends and accepts.
export declare const WEIGHT_UNITS: readonly ['kg', 'lb']
export type WeightUnit = (typeof WEIGHT_UNITS)[number]

// The body GET /api/settings and PUT /api/settings answer.
export type UserSettings = { weightUnit: WeightUnit }

// The body PUT /api/settings sends.
export type UserSettingsInput = { weightUnit: WeightUnit }
