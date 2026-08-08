<script setup lang="ts">
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { Landmark, Gauge, Users, WalletCards, ArrowLeftRight, ShieldAlert, HandCoins, ScrollText, BookOpen, Search, Bell, LogOut, ChevronDown } from 'lucide-vue-next'
const route = useRoute(); const router = useRouter(); const auth = useAuthStore()
const nav = [['dashboard',Gauge],['customers',Users],['accounts',WalletCards],['payments',ArrowLeftRight],['fraud',ShieldAlert],['loans',HandCoins],['audit',ScrollText],['ledger',BookOpen]]
function out(){ auth.logout(); router.push('/login') }
</script>
<template><div class="ops-shell">
  <aside class="ops-sidebar"><div class="ops-brand"><span><Landmark /></span><div>AURELIA<small>OPERATIONS</small></div></div><p class="nav-label">WORKSPACE</p><nav><RouterLink v-for="[name,icon] in nav" :key="String(name)" :to="name==='dashboard'?'/':`/${name}`" :class="{active:route.name===name}"><component :is="icon" :size="17"/><span>{{ String(name).charAt(0).toUpperCase()+String(name).slice(1) }}</span><i v-if="name==='payments'">12</i><i v-if="name==='fraud'" class="danger">5</i></RouterLink></nav><div class="environment"><span></span><div><b>Production</b><small>All systems operational</small></div></div></aside>
  <main class="ops-main"><header><div class="search"><Search :size="17"/><input placeholder="Search customers, payments, IDs…"/><kbd>⌘ K</kbd></div><div class="header-actions"><span class="shift">EU SHIFT · 08:42 UTC</span><button><Bell :size="18"/><i></i></button><div class="staff">AO</div><div><b>Amelia Okafor</b><small>Operations Lead</small></div><ChevronDown :size="15"/><button @click="out" title="Sign out"><LogOut :size="17"/></button></div></header><div class="ops-page"><slot/></div></main>
</div></template>
