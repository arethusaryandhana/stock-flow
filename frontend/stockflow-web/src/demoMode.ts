// Public demo build only (VITE_DEMO_MODE=true). The demo accounts are public by design; the API
// runs with Demo:Enabled so visitors cannot change their credentials or lock each other out.
export const demoMode = import.meta.env.VITE_DEMO_MODE === 'true'

export const demoPassword = 'StockFlow123!'

export const demoAccounts = [
  { labelKey: 'login.demoAdmin', email: 'admin@stockflow.local' },
  { labelKey: 'login.demoManager', email: 'manager@stockflow.local' },
  { labelKey: 'login.demoStaff', email: 'staff@stockflow.local' },
] as const
