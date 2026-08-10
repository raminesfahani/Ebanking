<script setup lang="ts">
import { onMounted, onUnmounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '@/stores/auth'
import {
  Landmark,
  LayoutDashboard,
  WalletCards,
  ArrowLeftRight,
  CreditCard,
  HandCoins,
  FileText,
  Settings,
  LogOut,
  Bell,
  Menu,
  X,
  ChevronDown,
  ShieldCheck,
} from 'lucide-vue-next'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const { t } = useI18n()

const navOpen = ref(false)
const noticesOpen = ref(false)
const userOpen = ref(false)

const nav = [
  ['dashboard', LayoutDashboard],
  ['accounts', WalletCards],
  ['transfer', ArrowLeftRight],
  ['cards', CreditCard],
  ['loans', HandCoins],
  ['statements', FileText],
  ['settings', Settings],
] as const

function closeMenus() {
  navOpen.value = false
  noticesOpen.value = false
  userOpen.value = false
}

function go(path: string) {
  closeMenus()
  router.push(path)
}

function signOut() {
  auth.logout()
  router.push('/login')
}

function onKey(e: KeyboardEvent) {
  if (e.key === 'Escape') closeMenus()
}

onMounted(async () => {
  window.addEventListener('keydown', onKey)
  if (auth.token && !auth.customerId) {
    try {
      await auth.ensureCustomerProfile()
    } catch {
      /* BankingView surfaces errors */
    }
  }
})

onUnmounted(() => window.removeEventListener('keydown', onKey))
</script>

<template>
  <div class="min-h-screen lg:flex" :class="{ 'overflow-hidden': navOpen }">
    <div
      v-if="navOpen"
      class="fixed inset-0 z-40 bg-sidebar/40 backdrop-blur-sm lg:hidden"
      @click="navOpen = false"
    />

    <aside
      class="fixed inset-y-0 start-0 z-50 flex w-[17rem] flex-col bg-sidebar text-sidebar-foreground transition-transform duration-300 lg:translate-x-0"
      :class="navOpen ? 'translate-x-0' : '-translate-x-full rtl:translate-x-full lg:rtl:translate-x-0'"
    >
      <div class="flex items-center gap-3 px-5 pb-2 pt-7">
        <span class="grid h-11 w-11 place-items-center rounded-xl bg-white/10 ring-1 ring-white/15">
          <Landmark :size="20" />
        </span>
        <div class="min-w-0 flex-1">
          <div class="font-display text-2xl leading-none">Aurelia</div>
          <div class="mt-1 text-[10px] font-bold tracking-[0.22em] text-white/50">PRIVATE BANK</div>
        </div>
        <button
          type="button"
          class="grid h-9 w-9 place-items-center rounded-lg text-white/70 hover:bg-white/10 lg:hidden"
          @click="navOpen = false"
        >
          <X :size="18" />
        </button>
      </div>

      <p class="mt-8 px-6 text-[10px] font-bold tracking-[0.18em] text-white/40">WORKSPACE</p>
      <nav class="mt-3 flex flex-1 flex-col gap-1 px-3">
        <a
          v-for="[name, icon] in nav"
          :key="name"
          href="#"
          class="flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm text-white/65 transition-colors hover:bg-sidebar-accent hover:text-sidebar-accent-foreground"
          :class="{ 'bg-sidebar-accent text-sidebar-accent-foreground shadow-[inset_3px_0_0_var(--sidebar-ring)]': route.name === name }"
          @click.prevent="go(name === 'dashboard' ? '/' : `/${name}`)"
        >
          <component :is="icon" :size="18" />
          <span>{{ t(`nav.${name}`) }}</span>
        </a>
      </nav>

      <div class="mx-4 mb-5 rounded-2xl border border-white/10 bg-white/5 p-3">
        <div class="flex items-start gap-2.5">
          <ShieldCheck class="mt-0.5 text-teal-200" :size="18" />
          <div>
            <div class="text-xs font-semibold">Secure session</div>
            <div class="mt-0.5 text-[11px] text-white/55">Encrypted banking workspace</div>
          </div>
        </div>
        <button
          type="button"
          class="mt-3 flex w-full items-center justify-center gap-2 rounded-xl bg-white/10 px-3 py-2 text-xs font-semibold text-white/85 hover:bg-white/15"
          @click="signOut"
        >
          <LogOut :size="15" /> Sign out
        </button>
      </div>
    </aside>

    <main class="min-h-screen flex-1 lg:ms-[17rem]">
      <header class="sticky top-0 z-30 flex h-[4.5rem] items-center justify-between gap-3 border-b border-border/80 bg-background/80 px-4 backdrop-blur-xl sm:px-8">
        <div class="flex items-center gap-3">
          <button
            type="button"
            class="grid h-10 w-10 place-items-center rounded-xl border border-border bg-card lg:hidden"
            @click="navOpen = !navOpen"
          >
            <Menu :size="18" />
          </button>
          <div class="hidden items-center gap-2 text-xs text-muted-foreground sm:flex">
            <span class="h-1.5 w-1.5 rounded-full bg-success" />
            Secure session
          </div>
        </div>

        <div class="flex items-center gap-2 sm:gap-3">
          <div class="relative">
            <button
              type="button"
              class="relative grid h-10 w-10 place-items-center rounded-xl border border-border bg-card text-foreground hover:bg-muted"
              @click="noticesOpen = !noticesOpen; userOpen = false"
            >
              <Bell :size="18" />
              <i class="absolute end-2.5 top-2.5 h-1.5 w-1.5 rounded-full bg-teal-500" />
            </button>
            <div
              v-if="noticesOpen"
              class="absolute end-0 mt-2 w-72 rounded-2xl border border-border bg-card p-3 shadow-lg animate-in"
            >
              <div class="px-2 pb-2 text-xs font-bold tracking-[0.14em] text-muted-foreground">NOTIFICATIONS</div>
              <button
                type="button"
                class="w-full rounded-xl px-3 py-2.5 text-start text-sm hover:bg-muted"
                @click="go('/statements')"
              >
                <b class="block font-semibold">Statement ready</b>
                <span class="text-xs text-muted-foreground">Review recent activity anytime</span>
              </button>
              <button
                type="button"
                class="w-full rounded-xl px-3 py-2.5 text-start text-sm hover:bg-muted"
                @click="go('/transfer')"
              >
                <b class="block font-semibold">Move money securely</b>
                <span class="text-xs text-muted-foreground">Internal, SWIFT, or Iran rail</span>
              </button>
            </div>
          </div>

          <div class="relative">
            <button
              type="button"
              class="flex items-center gap-2.5 rounded-2xl border border-border bg-card px-2.5 py-1.5 hover:bg-muted"
              @click="userOpen = !userOpen; noticesOpen = false"
            >
              <div class="grid h-9 w-9 place-items-center rounded-full bg-accent text-xs font-bold text-accent-foreground">
                {{ auth.initials }}
              </div>
              <div class="hidden text-start sm:block">
                <div class="text-sm font-semibold leading-tight">{{ auth.displayName }}</div>
                <div class="text-[11px] text-muted-foreground">{{ auth.roleLabel }}</div>
              </div>
              <ChevronDown :size="15" class="hidden text-muted-foreground sm:block" />
            </button>
            <div
              v-if="userOpen"
              class="absolute end-0 mt-2 w-56 rounded-2xl border border-border bg-card p-2 shadow-lg animate-in"
            >
              <div class="border-b border-border px-3 py-2">
                <div class="text-sm font-semibold">{{ auth.displayName }}</div>
                <div class="truncate text-xs text-muted-foreground">{{ auth.email }}</div>
              </div>
              <button
                type="button"
                class="mt-1 flex w-full items-center gap-2 rounded-xl px-3 py-2 text-sm hover:bg-muted"
                @click="go('/settings')"
              >
                <Settings :size="15" /> Preferences
              </button>
              <button
                type="button"
                class="flex w-full items-center gap-2 rounded-xl px-3 py-2 text-sm hover:bg-muted"
                @click="signOut"
              >
                <LogOut :size="15" /> Sign out
              </button>
            </div>
          </div>
        </div>
      </header>

      <div class="mx-auto max-w-[1180px] px-4 py-8 sm:px-8">
        <slot />
      </div>
    </main>
  </div>
</template>
