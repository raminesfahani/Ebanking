<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { Landmark, ShieldCheck, ArrowRight } from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'
import { Button, Input, Label, Card } from '@/components/ui'

const remembered = localStorage.getItem('customer_remember_email') || 'customer@ebank.local'
const email = ref(remembered)
const password = ref('Customer123!')
const remember = ref(!!localStorage.getItem('customer_remember_email'))
const helpOpen = ref(false)
const auth = useAuthStore()
const router = useRouter()

async function submit() {
  try {
    if (remember.value) localStorage.setItem('customer_remember_email', email.value)
    else localStorage.removeItem('customer_remember_email')
    await auth.login(email.value, password.value)
    router.push('/')
  } catch {
    /* store surfaces error */
  }
}

onMounted(() => {
  if (localStorage.getItem('customer_token')) router.replace('/')
})
</script>

<template>
  <div class="grid min-h-screen lg:grid-cols-2">
    <section class="hero-gradient relative hidden overflow-hidden text-primary-foreground lg:flex lg:flex-col lg:justify-between lg:p-12 xl:p-16">
      <div class="pointer-events-none absolute -left-24 bottom-0 h-[28rem] w-[28rem] rounded-full border border-white/10" />
      <div class="pointer-events-none absolute right-0 top-10 h-72 w-72 rounded-full bg-white/5 blur-2xl" />
      <div class="relative z-10 flex items-center gap-3 animate-in">
        <span class="grid h-11 w-11 place-items-center rounded-xl bg-white/10 ring-1 ring-white/20">
          <Landmark :size="20" />
        </span>
        <div>
          <div class="font-display text-2xl">Aurelia</div>
          <div class="text-[10px] font-bold tracking-[0.22em] text-white/60">PRIVATE BANK</div>
        </div>
      </div>
      <div class="relative z-10 max-w-lg animate-in animate-in-delay">
        <p class="mb-3 text-xs font-bold tracking-[0.2em] text-white/55">BANKING, REFINED</p>
        <h1 class="font-display text-5xl leading-[1.05] xl:text-6xl">
          Your money,<br /><span class="text-teal-200">beautifully clear.</span>
        </h1>
        <p class="mt-5 max-w-md text-base leading-relaxed text-white/70">
          A modern private banking workspace with calm clarity and precise control.
        </p>
      </div>
      <div class="relative z-10 flex items-start gap-3 rounded-2xl bg-white/8 p-4 ring-1 ring-white/15 backdrop-blur animate-in animate-in-delay-2">
        <ShieldCheck class="mt-0.5 text-teal-200" :size="20" />
        <div>
          <div class="text-sm font-semibold">Bank-grade protection</div>
          <div class="text-xs text-white/65">Encrypted sessions and continuous transaction monitoring.</div>
        </div>
      </div>
    </section>

    <section class="flex items-center justify-center px-6 py-12">
      <Card class="w-full max-w-md animate-in p-8 shadow-lg">
        <div class="mb-6 flex items-center gap-3 lg:hidden">
          <span class="grid h-10 w-10 place-items-center rounded-xl bg-primary text-primary-foreground">
            <Landmark :size="18" />
          </span>
          <div>
            <div class="font-display text-xl">Aurelia</div>
            <div class="text-[10px] font-bold tracking-[0.18em] text-muted-foreground">PRIVATE BANK</div>
          </div>
        </div>
        <p class="text-xs font-bold tracking-[0.18em] text-muted-foreground">WELCOME BACK</p>
        <h2 class="mt-2 font-display text-3xl">Sign in</h2>
        <p class="mt-1 text-sm text-muted-foreground">Use your private banking credentials.</p>
        <form class="mt-6" @submit.prevent="submit">
          <Label for="email">Email address</Label>
          <Input id="email" v-model="email" type="email" autocomplete="email" />
          <Label for="password">Password</Label>
          <Input id="password" v-model="password" type="password" autocomplete="current-password" />
          <div class="mt-4 flex items-center justify-between text-xs">
            <label class="flex items-center gap-2 text-muted-foreground">
              <input v-model="remember" type="checkbox" class="accent-primary" /> Remember me
            </label>
            <a href="#" class="font-medium" @click.prevent="helpOpen = !helpOpen">Forgot password?</a>
          </div>
          <p v-if="helpOpen" class="mt-3 rounded-lg bg-accent px-3 py-2 text-xs text-accent-foreground">
            Demo: customer@ebank.local / Customer123!
          </p>
          <p v-if="auth.error" class="mt-3 text-sm text-destructive">{{ auth.error }}</p>
          <Button type="submit" class="mt-5 w-full" size="lg" :disabled="auth.loading">
            {{ auth.loading ? 'Signing in…' : 'Sign in securely' }}
            <ArrowRight :size="16" />
          </Button>
        </form>
      </Card>
    </section>
  </div>
</template>
