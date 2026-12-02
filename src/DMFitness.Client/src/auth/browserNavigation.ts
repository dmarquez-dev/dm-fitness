// The only place the auth module leaves the SPA; tests replace this module with vi.mock.
export function navigateTo(url: string): void {
  window.location.assign(url)
}
