import { createRouter, createWebHistory } from 'vue-router'
import Login from '@/pages/Login.vue'
import OperationsView from '@/pages/OperationsView.vue'
const sections = ['dashboard', 'customers', 'accounts', 'payments', 'fraud', 'loans', 'audit', 'ledger']
export const router = createRouter({ history: createWebHistory(), routes: [
  { path: '/login', name: 'login', component: Login, meta: { public: true } },
  ...sections.map((name) => ({ path: name === 'dashboard' ? '/' : `/${name}`, name, component: OperationsView })),
] })
router.beforeEach((to) => {
  const active = Boolean(localStorage.getItem('admin_token'))
  if (!to.meta.public && !active) return { name: 'login' }
  if (to.name === 'login' && active) return { name: 'dashboard' }
})
