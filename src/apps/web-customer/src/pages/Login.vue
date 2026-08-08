<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { Landmark, ShieldCheck, ArrowRight } from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'
import { Button, Input, Label } from '@/components/ui'
const email = ref('customer@ebank.local'); const password = ref('Customer123!')
const auth = useAuthStore(); const router = useRouter()
async function submit() { try { await auth.login(email.value, password.value); router.push('/') } catch { /* displayed by store */ } }
</script>
<template>
  <div class="login">
    <section class="login-story">
      <div class="brand light"><span class="brand-mark"><Landmark :size="21" /></span><span>Aurelia<small>PRIVATE BANK</small></span></div>
      <div class="story-copy"><p class="eyebrow">BANKING, CONSIDERED</p><h1>Your financial life,<br><em>beautifully clear.</em></h1><p>Thoughtful tools, global reach, and the confidence to move forward.</p></div>
      <div class="trust"><ShieldCheck :size="20" /><span><b>Protected by bank-grade security</b><small>Your session and data are encrypted end-to-end.</small></span></div>
    </section>
    <section class="login-form"><div class="login-inner"><p class="eyebrow">WELCOME BACK</p><h2>Sign in to your account</h2><p class="muted">Use your private banking credentials.</p>
      <form @submit.prevent="submit"><Label for="email">Email address</Label><Input id="email" v-model="email" type="email" autocomplete="email" /><Label for="password">Password</Label><Input id="password" v-model="password" type="password" autocomplete="current-password" /><div class="form-row"><label><input type="checkbox" /> Remember me</label><a href="#">Forgot password?</a></div><p v-if="auth.error" class="error">{{ auth.error }}</p><Button type="submit" :disabled="auth.loading">{{ auth.loading ? 'Signing in…' : 'Sign in securely' }} <ArrowRight :size="18" /></Button></form>
      <p class="help">Need help? <a href="#">Contact private client support</a></p>
    </div></section>
  </div>
</template>
