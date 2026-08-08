<script setup lang="ts">
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { Landmark, LayoutDashboard, WalletCards, ArrowLeftRight, CreditCard, HandCoins, FileText, Settings, LogOut, Bell, Menu } from 'lucide-vue-next'
const route = useRoute(); const router = useRouter(); const auth = useAuthStore(); const { t } = useI18n()
const nav = [
  ['dashboard', LayoutDashboard], ['accounts', WalletCards], ['transfer', ArrowLeftRight], ['cards', CreditCard],
  ['loans', HandCoins], ['statements', FileText], ['settings', Settings],
]
function signOut() { auth.logout(); router.push('/login') }
</script>
<template>
  <div class="app-shell">
    <aside class="sidebar">
      <div class="brand"><span class="brand-mark"><Landmark :size="21" /></span><span>Aurelia<small>PRIVATE BANK</small></span></div>
      <nav><RouterLink v-for="[name, icon] in nav" :key="String(name)" :to="name === 'dashboard' ? '/' : `/${name}`" :class="{ active: route.name === name }"><component :is="icon" :size="19" /><span>{{ t(`nav.${name}`) }}</span></RouterLink></nav>
      <button class="signout" @click="signOut"><LogOut :size="18" /> Sign out</button>
    </aside>
    <main class="main">
      <header class="topbar"><button class="mobile-menu"><Menu /></button><span class="secure">● Secure session</span><div class="top-actions"><button class="icon-button"><Bell :size="19" /></button><div class="avatar">AM</div><div><b>Alex Morgan</b><small>Premier client</small></div></div></header>
      <div class="page"><slot /></div>
    </main>
  </div>
</template>
