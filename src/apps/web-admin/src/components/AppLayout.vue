<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { api } from '@/api/client'
import { Button } from '@/components/ui'
import {
  Landmark, Gauge, Users, WalletCards, ArrowLeftRight, ShieldAlert, HandCoins,
  ScrollText, BookOpen, Search, Bell, LogOut, ChevronDown, Menu, X,
} from 'lucide-vue-next'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const navOpen = ref(false)
const noticesOpen = ref(false)
const staffOpen = ref(false)
const query = ref('')
const paymentCount = ref(0)
const fraudCount = ref(0)
const shiftClock = ref('')

const nav = [
  ['dashboard', Gauge],
  ['customers', Users],
  ['accounts', WalletCards],
  ['payments', ArrowLeftRight],
  ['fraud', ShieldAlert],
  ['loans', HandCoins],
  ['audit', ScrollText],
  ['ledger', BookOpen],
] as const

const searchTarget = computed(() => {
  const q = query.value.trim().toLowerCase()
  if (!q) return null
  if (q.startsWith('pay') || q.includes('payment')) return '/payments'
  if (q.startsWith('frd') || q.includes('fraud')) return '/fraud'
  if (q.startsWith('loa') || q.includes('loan')) return '/loans'
  if (q.startsWith('cus') || q.includes('customer') || q.includes('kyc')) return '/customers'
  if (q.startsWith('acc') || q.includes('account')) return '/accounts'
  if (q.includes('audit') || q.includes('log')) return '/audit'
  if (q.includes('ledger') || q.includes('journal')) return '/ledger'
  return `/${String(route.name) === 'dashboard' ? 'customers' : String(route.name)}?q=${encodeURIComponent(query.value.trim())}`
})

function out() {
  auth.logout()
  router.push('/login')
}

function go(path: string) {
  navOpen.value = false
  noticesOpen.value = false
  staffOpen.value = false
  router.push(path)
}

function runSearch() {
  const target = searchTarget.value
  if (!target) return
  go(target)
  query.value = ''
}

function tick() {
  const now = new Date()
  shiftClock.value = now.toISOString().slice(11, 16) + ' UTC'
}

async function loadBadges() {
  try {
    const [payments, fraud] = await Promise.all([
      api.get('/payments').then((r) => (Array.isArray(r.data) ? r.data : [])).catch(() => []),
      api.get('/fraud').then((r) => (Array.isArray(r.data) ? r.data : [])).catch(() => []),
    ])
    paymentCount.value = payments.filter((p: Record<string, unknown>) => Number(p.state) < 4).length
    fraudCount.value = fraud.filter((f: Record<string, unknown>) => Number(f.decision) === 1).length
  } catch {
    paymentCount.value = 0
    fraudCount.value = 0
  }
}

function onKey(e: KeyboardEvent) {
  if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 'k') {
    e.preventDefault()
    document.getElementById('ops-search')?.focus()
  }
  if (e.key === 'Escape') {
    navOpen.value = false
    noticesOpen.value = false
    staffOpen.value = false
  }
}

let timer: number | undefined
onMounted(() => {
  tick()
  timer = window.setInterval(tick, 30_000)
  window.addEventListener('keydown', onKey)
  void loadBadges()
})
onUnmounted(() => {
  if (timer) window.clearInterval(timer)
  window.removeEventListener('keydown', onKey)
})
</script>

<template>
  <div class="min-h-screen lg:grid lg:grid-cols-[16.5rem_1fr]">
    <div
      v-if="navOpen"
      class="fixed inset-0 z-40 bg-black/40 backdrop-blur-[2px] lg:hidden"
      @click="navOpen = false"
    />

    <aside
      class="fixed inset-y-0 left-0 z-50 flex w-[16.5rem] flex-col bg-sidebar text-sidebar-foreground transition-transform duration-300 lg:static lg:translate-x-0"
      :class="navOpen ? 'translate-x-0' : '-translate-x-full lg:translate-x-0'"
    >
      <div class="flex items-center gap-3 px-5 py-5">
        <span class="grid h-10 w-10 place-items-center rounded-xl bg-white/10 ring-1 ring-white/15">
          <Landmark :size="18" />
        </span>
        <div class="min-w-0 flex-1">
          <div class="font-display text-xl leading-none">Aurelia</div>
          <div class="mt-1 text-[10px] font-bold tracking-[0.2em] text-white/50">OPERATIONS</div>
        </div>
        <button class="rounded-lg p-1.5 text-white/70 hover:bg-white/10 lg:hidden" type="button" @click="navOpen = false">
          <X :size="16" />
        </button>
      </div>

      <p class="mb-2 px-5 text-[10px] font-bold tracking-[0.18em] text-white/40">WORKSPACE</p>
      <nav class="flex flex-1 flex-col gap-1 px-3">
        <a
          v-for="[name, icon] in nav"
          :key="name"
          href="#"
          class="group flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm text-white/65 transition hover:bg-sidebar-accent hover:text-sidebar-accent-foreground"
          :class="route.name === name ? 'bg-sidebar-accent text-sidebar-accent-foreground shadow-sm' : ''"
          @click.prevent="go(name === 'dashboard' ? '/' : `/${name}`)"
        >
          <component :is="icon" :size="17" class="opacity-80" />
          <span class="capitalize">{{ name }}</span>
          <span
            v-if="name === 'payments' && paymentCount"
            class="ms-auto rounded-full bg-sky-300/90 px-2 py-0.5 text-[10px] font-bold text-slate-900"
          >{{ paymentCount }}</span>
          <span
            v-if="name === 'fraud' && fraudCount"
            class="ms-auto rounded-full bg-rose-400 px-2 py-0.5 text-[10px] font-bold text-white"
          >{{ fraudCount }}</span>
        </a>
      </nav>

      <div class="m-4 mt-auto flex items-start gap-3 rounded-xl border border-sidebar-border bg-white/5 p-3">
        <span class="mt-1 h-2 w-2 rounded-full bg-emerald-400" />
        <div>
          <div class="text-xs font-semibold">Production</div>
          <div class="text-[11px] text-white/50">All systems operational</div>
        </div>
      </div>
    </aside>

    <main class="min-w-0">
      <header class="sticky top-0 z-30 flex h-16 items-center gap-3 border-b border-border bg-background/80 px-4 backdrop-blur-xl sm:px-6">
        <Button variant="ghost" size="icon" class="lg:hidden" @click="navOpen = !navOpen">
          <Menu :size="18" />
        </Button>

        <form class="flex min-w-0 flex-1 items-center gap-2 rounded-xl border border-border bg-card px-3 py-2 shadow-xs" @submit.prevent="runSearch">
          <Search :size="16" class="shrink-0 text-muted-foreground" />
          <input
            id="ops-search"
            v-model="query"
            class="min-w-0 flex-1 border-0 bg-transparent text-sm outline-none placeholder:text-muted-foreground"
            placeholder="Search customers, payments, IDs…"
          />
          <kbd class="hidden rounded-md border border-border px-1.5 py-0.5 text-[10px] text-muted-foreground sm:inline">⌘K</kbd>
        </form>

        <div class="flex items-center gap-2 sm:gap-3">
          <span class="hidden text-[11px] tracking-wide text-muted-foreground md:inline">EU SHIFT · {{ shiftClock || '—' }}</span>

          <div class="relative">
            <Button variant="ghost" size="icon" class="relative" @click="noticesOpen = !noticesOpen; staffOpen = false">
              <Bell :size="18" />
              <i v-if="fraudCount || paymentCount" class="absolute right-2 top-2 h-2 w-2 rounded-full bg-rose-500" />
            </Button>
            <div
              v-if="noticesOpen"
              class="absolute right-0 top-[calc(100%+0.5rem)] z-40 grid w-60 gap-1 rounded-xl border border-border bg-card p-2 shadow-lg animate-in"
            >
              <p class="px-2 py-1 text-[10px] font-bold tracking-[0.14em] text-muted-foreground">QUEUE ALERTS</p>
              <button type="button" class="rounded-lg px-3 py-2 text-left text-sm hover:bg-muted" @click="go('/payments')">
                {{ paymentCount }} open payments
              </button>
              <button type="button" class="rounded-lg px-3 py-2 text-left text-sm hover:bg-muted" @click="go('/fraud')">
                {{ fraudCount }} fraud reviews
              </button>
            </div>
          </div>

          <div class="relative">
            <button
              type="button"
              class="flex items-center gap-2 rounded-xl px-1.5 py-1 text-left transition hover:bg-muted"
              @click="staffOpen = !staffOpen; noticesOpen = false"
            >
              <div class="grid h-9 w-9 place-items-center rounded-full bg-accent text-xs font-bold text-accent-foreground">
                {{ auth.initials }}
              </div>
              <div class="hidden sm:block">
                <div class="text-sm font-semibold leading-tight">{{ auth.displayName }}</div>
                <div class="text-[11px] text-muted-foreground">{{ auth.roleLabel }}</div>
              </div>
              <ChevronDown :size="14" class="hidden text-muted-foreground sm:block" />
            </button>
            <div
              v-if="staffOpen"
              class="absolute right-0 top-[calc(100%+0.5rem)] z-40 grid w-52 gap-1 rounded-xl border border-border bg-card p-2 shadow-lg animate-in"
            >
              <button type="button" class="rounded-lg px-3 py-2 text-left text-sm hover:bg-muted" @click="go('/audit')">
                Open audit log
              </button>
              <button type="button" class="rounded-lg px-3 py-2 text-left text-sm hover:bg-muted" @click="out">
                Sign out
              </button>
            </div>
          </div>

          <Button variant="ghost" size="icon" title="Sign out" @click="out">
            <LogOut :size="17" />
          </Button>
        </div>
      </header>

      <div class="mx-auto max-w-[1400px] px-4 py-6 sm:px-6 lg:px-8">
        <slot />
      </div>
    </main>
  </div>
</template>
