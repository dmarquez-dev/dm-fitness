import { renderHook } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'

import { useAuth } from './useAuth'

describe('useAuth', () => {
  it('throws an error naming AuthProvider when called outside an AuthProvider', () => {
    // React reports the render error to console.error before rethrowing it; keep the output clean.
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {})

    expect(() => renderHook(() => useAuth())).toThrow(/AuthProvider/)

    consoleError.mockRestore()
  })
})
