import { createRouter, createWebHistory } from 'vue-router'
import Login from '@/pages/Login.vue'
import BankingView from '@/pages/BankingView.vue'

const routes = [
  { path: '/login', name: 'login', component: Login, meta: { public: true } },
  ...['dashboard', 'accounts', 'transfer', 'cards', 'loans', 'statements', 'settings'].map((name) => ({
    path: name === 'dashboard' ? '/' : `/${name}`, name, component: BankingView,
  })),
]
export const router = createRouter({ history: createWebHistory(), routes })
router.beforeEach((to) => {
  const signedIn = Boolean(localStorage.getItem('customer_token'))
  if (!to.meta.public && !signedIn) return { name: 'login' }
  if (to.name === 'login' && signedIn) return { name: 'dashboard' }
})
