export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy'

export type HealthCheck = { name: string; status: HealthStatus }

export type HealthResponse = { status: HealthStatus; checks: HealthCheck[] }
