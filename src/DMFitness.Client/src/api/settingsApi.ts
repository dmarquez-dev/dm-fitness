import type { UserSettings, UserSettingsInput } from '../types/settings'

import { apiClient } from './client'

const settingsPath = '/api/settings'

// The signed-in user's own settings: the API identifies the user from the session, so no id is sent.
export const settingsApi = {
  get: (): Promise<UserSettings> => apiClient.get<UserSettings>(settingsPath),

  // Resolves the settings now saved, which the API answers on a 200.
  update: (input: UserSettingsInput): Promise<UserSettings> => apiClient.put<UserSettings>(settingsPath, input),
}
