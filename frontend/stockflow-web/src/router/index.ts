import { h } from 'vue'
import { createRouter, createWebHistory } from 'vue-router'
import Login from '../presentation/Login.vue'
import { useAuthStore } from '../stores/auth'
import { api } from '../infrastructure/api'

// Lazy-loaded pages keep the initial bundle small; Login stays eager for the first paint.
const Dashboard = () => import('../presentation/Dashboard.vue')
const Products = () => import('../presentation/Products.vue')
const StockMovements = () => import('../presentation/StockMovements.vue')
const StockAdjustments = () => import('../presentation/StockAdjustments.vue')
const MasterData = () => import('../presentation/MasterData.vue')
const PurchaseOrders = () => import('../presentation/PurchaseOrders.vue')
const SalesOrders = () => import('../presentation/SalesOrders.vue')
const Reports = () => import('../presentation/Reports.vue')
const Receiving = () => import('../presentation/Receiving.vue')
const OperationalSuppliers = () => import('../presentation/OperationalSuppliers.vue')
const AuditHistory = () => import('../presentation/AuditHistory.vue')
const Settings = () => import('../presentation/Settings.vue')
const Users = () => import('../presentation/Users.vue')
const RoleAccess = () => import('../presentation/RoleAccess.vue')
const AccessHistory = () => import('../presentation/AccessHistory.vue')

// Rendered with h() because the runtime-only Vue build cannot compile string templates.
const Forbidden = {
  render: () => h('div', { class: 'page' }, [
    h('div', { class: 'surface-card', style: 'padding:2rem' }, [
      h('h1', 'Akses ditolak'),
      h('p', 'Role Anda tidak memiliki akses ke halaman ini.'),
    ]),
  ]),
}

const sessionKeys = ['stockflow_authenticated', 'stockflow_name', 'stockflow_email', 'stockflow_role']

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', component: Login },
    { path: '/', component: Dashboard, meta: { auth: true, permission: 'menu.dashboard' } },
    { path: '/products', component: Products, meta: { auth: true, permission: 'menu.products' } },
    { path: '/inventory/movements', component: StockMovements, meta: { auth: true, permission: 'menu.movements' } },
    { path: '/inventory/adjustments', component: StockAdjustments, meta: { auth: true, permission: 'menu.adjustments' } },
    { path: '/operations/purchase-orders', component: PurchaseOrders, meta: { auth: true, permission: 'menu.purchase-orders' } },
    { path: '/operations/sales-orders', component: SalesOrders, meta: { auth: true, permission: 'menu.sales-orders' } },
    { path: '/reports', component: Reports, meta: { auth: true, permission: 'menu.reports' } },
    { path: '/operations/receiving', component: Receiving, meta: { auth: true, permission: 'menu.receiving' } },
    { path: '/operations/suppliers', component: OperationalSuppliers, meta: { auth: true, permission: 'menu.suppliers' } },
    { path: '/master-data', redirect: '/master-data/categories', meta: { auth: true } },
    { path: '/master-data/categories', component: MasterData, props: { entity: 'categories' }, meta: { auth: true, permission: 'menu.master.categories' } },
    { path: '/master-data/products', component: MasterData, props: { entity: 'products' }, meta: { auth: true, permission: 'menu.master.products' } },
    { path: '/master-data/suppliers', component: MasterData, props: { entity: 'suppliers' }, meta: { auth: true, permission: 'menu.master.suppliers' } },
    { path: '/master-data/customers', component: MasterData, props: { entity: 'customers' }, meta: { auth: true, permission: 'menu.master.customers' } },
    { path: '/admin/audit-history', component: AuditHistory, meta: { auth: true, permission: 'menu.audit' } },
    { path: '/admin/users', component: Users, meta: { auth: true, permission: 'menu.users' } },
    { path: '/admin/roles', component: RoleAccess, props: { mode: 'roles' }, meta: { auth: true, permission: 'menu.roles' } },
    { path: '/admin/access', component: RoleAccess, props: { mode: 'access' }, meta: { auth: true, permission: 'menu.access' } },
    { path: '/admin/access-history', component: AccessHistory, meta: { auth: true, permission: 'menu.access-history' } },
    { path: '/settings', component: Settings, meta: { auth: true, permission: 'menu.settings' } },
    { path: '/forbidden', component: Forbidden, meta: { auth: true } },
  ],
})

async function restoreSession(auth: ReturnType<typeof useAuthStore>) {
  if (sessionStorage.getItem('stockflow_authenticated') === 'true') return true

  try {
    const { data } = await api.get<{ fullName: string; email: string; role: string }>('/auth/session')
    auth.setSession(data)
    return true
  } catch {
    sessionKeys.forEach((key) => sessionStorage.removeItem(key))
    return false
  }
}

router.beforeEach(async (to) => {
  const auth = useAuthStore()
  const hasSession = await restoreSession(auth)

  if (to.path === '/login') return hasSession ? '/' : true
  if (to.meta.auth && !hasSession) return '/login'
  if (to.meta.auth) {
    try {
      await auth.refreshAccess()
    } catch {
      return '/login'
    }
    if (to.meta.permission && !auth.can(to.meta.permission as string)) return '/forbidden'
  }
  return true
})

export default router
