// Applies the stored theme before first paint. Kept as a file (not inline) so the CSP can forbid inline scripts.
(() => {
  const stored = localStorage.getItem('stockflow_theme')
  const preference = stored === 'light' || stored === 'dark' ? stored : 'system'
  const resolved = preference === 'system'
    ? (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light')
    : preference
  document.documentElement.dataset.theme = resolved
  document.documentElement.dataset.themePreference = preference
  document.documentElement.style.colorScheme = resolved
  document.querySelector('meta[name="theme-color"]')?.setAttribute('content', resolved === 'dark' ? '#111a28' : '#3567d6')
})()
