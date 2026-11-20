import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach, vi } from 'vitest'

// jsdom does not implement scrollTo, which TanStack Router calls when it restores scroll on load.
window.scrollTo = () => {}

// globals: false means Testing Library cannot register its own cleanup, so unmount here, and
// reset mocks so no test depends on another's arrangement.
afterEach(() => {
  cleanup()
  vi.resetAllMocks()
})
