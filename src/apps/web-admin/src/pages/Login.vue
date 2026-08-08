<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { Landmark, ShieldCheck, ArrowRight, LockKeyhole } from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'
import { Button, Input, Label } from '@/components/ui'
const email=ref('admin@ebank.local');const password=ref('Admin123!');const auth=useAuthStore();const router=useRouter()
async function submit(){try{await auth.login(email.value,password.value);router.push('/')}catch{/* store message */}}
</script>
<template><div class="staff-login"><section class="staff-intro"><div class="ops-brand large"><span><Landmark/></span><div>AURELIA<small>OPERATIONS</small></div></div><div><p class="eyebrow">AUTHORIZED PERSONNEL ONLY</p><h1>Clarity for every<br><em>critical decision.</em></h1><p>One secure workspace for banking operations, risk, and customer care.</p></div><div class="security-note"><ShieldCheck/><span><b>Protected environment</b><small>Activity is monitored and recorded for audit.</small></span></div></section><section class="staff-form"><div><LockKeyhole class="login-icon"/><p class="eyebrow">STAFF ACCESS</p><h2>Sign in to Operations</h2><p class="muted">Use your assigned staff credentials.</p><form @submit.prevent="submit"><Label>Email address</Label><Input v-model="email" type="email"/><Label>Password</Label><Input v-model="password" type="password"/><p v-if="auth.error" class="error">{{auth.error}}</p><Button :disabled="auth.loading">{{auth.loading?'Authenticating…':'Continue securely'}}<ArrowRight :size="17"/></Button></form><p class="support">Access issue? Contact the Service Desk · ext. 2900</p></div></section></div></template>
