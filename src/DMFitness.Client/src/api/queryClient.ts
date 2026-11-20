import { QueryClient } from '@tanstack/react-query'

// At most one retry before a query shows its error state (contracts/health-page.md). Set here, on
// the application's defaults, so the test QueryClient's retry: false governs component tests.
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1 },
  },
})
