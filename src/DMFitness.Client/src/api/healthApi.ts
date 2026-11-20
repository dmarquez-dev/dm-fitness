import type { HealthResponse } from '../types/health'

import { apiClient } from './client'

export const healthApi = {
  get: (): Promise<HealthResponse> => apiClient.get<HealthResponse>('/health'),
}
