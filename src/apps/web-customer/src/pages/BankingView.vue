<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { money } from '@/lib/utils'
import AppLayout from '@/components/AppLayout.vue'
import { Button, Card, Input, Label, Select, Badge, Table, Textarea, Separator } from '@/components/ui'
import { ArrowUpRight, ArrowDownLeft, Plus, CreditCard, Download, Check, ShieldCheck, Landmark, ChevronRight, WalletCards } from 'lucide-vue-next'
const route = useRoute(); const { locale, t } = useI18n()
const rows = ref<Record<string, unknown>[]>([]); const loading = ref(false); const message = ref('')
const title = computed(() => ({ dashboard: 'Your financial overview', accounts: 'Accounts', transfer: 'Move money', cards: 'Cards', loans: 'Loans', statements: 'Statements', settings: 'Preferences' }[String(route.name)] || 'Banking'))
const endpoints: Record<string, string> = { accounts: '/accounts', cards: '/cards', loans: '/loans', statements: '/statements' }
async function load() { const endpoint = endpoints[String(route.name)]; if (!endpoint) return; loading.value = true; try { rows.value = (await api.get(endpoint)).data ?? [] } catch { rows.value = [] } finally { loading.value = false } }
watch(() => route.name, load); onMounted(load)
const accountType = ref('Checking'); const currency = ref('USD')
async function openAccount() { await api.post('/accounts', { type: accountType.value, currency: currency.value }); message.value = 'Your account request was submitted.'; await load() }
const rail = ref('internal'); const step = ref(1); const amount = ref('1250'); const recipient = ref('Maya Chen'); const note = ref('')
async function sendTransfer() { await api.post('/payments', { rail: rail.value, amount: Number(amount.value), recipient: recipient.value, note: note.value, currency: 'USD' }); step.value = 3 }
function setLocale(value: string | number) { locale.value = String(value); localStorage.setItem('locale', String(value)); document.documentElement.dir = value === 'fa' ? 'rtl' : 'ltr' }
const sampleActivity = [{ name: 'Acme Studio', meta: 'Card · Today', amount: -184.2 }, { name: 'Salary credit', meta: 'Transfer · Jun 24', amount: 6200 }, { name: 'Northwind Market', meta: 'Card · Jun 22', amount: -73.48 }]
</script>
<template>
  <AppLayout>
    <div class="page-heading"><div><p class="eyebrow">{{ route.name === 'dashboard' ? t('welcome') : 'PRIVATE BANKING' }}</p><h1>{{ title }}</h1><p class="muted">{{ route.name === 'dashboard' ? 'A considered view of your money and what matters next.' : 'Manage your finances securely in one place.' }}</p></div><Button v-if="route.name === 'accounts'" @click="message = 'open'"><Plus :size="18" /> Open account</Button></div>

    <template v-if="route.name === 'dashboard'">
      <section class="balance-hero"><div><p>{{ t('available') }}</p><strong>{{ money(248450.72) }}</strong><span>Across 3 accounts · Updated just now</span></div><div class="balance-actions"><button><ArrowUpRight /> Send</button><button><ArrowDownLeft /> Request</button><button><CreditCard /> Cards</button></div></section>
      <div class="metric-grid"><div><span>Everyday checking</span><b>{{ money(12680.24) }}</b><small>•• 4821</small></div><div><span>Premier savings</span><b>{{ money(210340.48) }}</b><small>4.25% APY</small></div><div><span>Global wallet</span><b>€23,840.00</b><small>EUR balance</small></div></div>
      <div class="content-grid"><Card><div class="section-title"><div><p class="eyebrow">RECENT</p><h2>Activity</h2></div><a href="/statements">View all</a></div><div class="activity" v-for="item in sampleActivity" :key="item.name"><span class="activity-icon"><ArrowUpRight :size="17" /></span><div><b>{{ item.name }}</b><small>{{ item.meta }}</small></div><strong :class="{ positive: item.amount > 0 }">{{ item.amount > 0 ? '+' : '' }}{{ money(item.amount) }}</strong></div></Card>
      <Card class="insight"><p class="eyebrow">AURELIA INSIGHT</p><Landmark :size="34" /><h2>Your cash is working harder.</h2><p>Your savings earned $742.18 in interest this quarter.</p><a href="#">View performance <ChevronRight :size="16" /></a></Card></div>
    </template>

    <template v-else-if="route.name === 'accounts'">
      <div v-if="message === 'open'" class="panel form-panel"><h2>Open a new account</h2><p class="muted">Choose the account that fits your goals.</p><div class="two-col"><div><Label>Account type</Label><Select v-model="accountType" :options="['Checking','Savings','Multi-currency']" /></div><div><Label>Currency</Label><Select v-model="currency" :options="['USD','EUR','GBP','IRR']" /></div></div><Button @click="openAccount">Submit request</Button></div>
      <div v-if="message && message !== 'open'" class="notice"><Check :size="18" />{{ message }}</div>
      <div class="account-list"><Card v-for="(row, i) in (rows.length ? rows : [{ type: 'Premier Checking', currency: 'USD', balance: 12680.24 },{ type: 'Growth Savings', currency: 'USD', balance: 210340.48 },{ type: 'Euro Wallet', currency: 'EUR', balance: 23840 }])" :key="i"><div class="account-top"><span class="account-icon"><WalletCards /></span><Badge>{{ String(row.status || 'ACTIVE') }}</Badge></div><h2>{{ row.type || row.accountType }}</h2><strong class="account-balance">{{ money(Number(row.balance || 0), String(row.currency || 'USD')) }}</strong><small>IBAN •••• •••• {{ 4821 + i }}</small><Separator /><a href="#">View details <ChevronRight :size="16" /></a></Card></div>
    </template>

    <template v-else-if="route.name === 'transfer'">
      <div class="transfer-layout"><section class="panel">
        <div class="steps"><span :class="{ current: step >= 1 }">1</span><i></i><span :class="{ current: step >= 2 }">2</span><i></i><span :class="{ current: step >= 3 }">3</span></div>
        <template v-if="step === 1"><h2>Transfer details</h2><Label>Payment rail</Label><div class="rail-picker"><button v-for="r in ['internal','swift','iran']" :key="r" :class="{ selected: rail === r }" @click="rail = r">{{ r === 'internal' ? 'Aurelia' : r.toUpperCase() }}<small>{{ r === 'internal' ? 'Instant' : r === 'swift' ? 'International' : 'Iran rail' }}</small></button></div><Label>Recipient</Label><Input v-model="recipient" /><Label>Amount</Label><div class="amount-input"><span>USD</span><Input v-model="amount" type="number" /></div><Label>Payment note (optional)</Label><Textarea v-model="note" /><Button @click="step = 2">Review transfer <ChevronRight :size="18" /></Button></template>
        <template v-else-if="step === 2"><h2>Confirm your transfer</h2><p class="muted">Review carefully. Transfers may not be reversible.</p><div class="confirm-row"><span>Recipient</span><b>{{ recipient }}</b></div><div class="confirm-row"><span>Rail</span><b>{{ rail.toUpperCase() }}</b></div><div class="confirm-row"><span>They receive</span><b>{{ money(Number(amount)) }}</b></div><div class="confirm-row"><span>Fee</span><b>$0.00</b></div><div class="notice"><ShieldCheck :size="18" />Protected by transaction monitoring</div><div class="button-row"><Button class="secondary" @click="step = 1">Back</Button><Button @click="sendTransfer">Confirm and send</Button></div></template>
        <template v-else><div class="success"><span><Check /></span><h2>Transfer submitted</h2><p>{{ money(Number(amount)) }} is on its way to {{ recipient }}.</p><Button @click="step = 1">Make another transfer</Button></div></template>
      </section><aside class="transfer-note"><ShieldCheck /><h3>Transfer with confidence</h3><p>We monitor every payment and will ask you to verify unusual activity.</p></aside></div>
    </template>

    <template v-else-if="route.name === 'cards'">
      <div class="cards-layout"><div class="bank-card"><div class="card-brand">AURELIA <Landmark /></div><span class="chip"></span><strong>•••• •••• •••• 4821</strong><div><span>ALEX MORGAN</span><span>12/29</span></div></div><div class="panel card-controls"><h2>Premier debit</h2><p class="muted">Connected to Everyday Checking</p><div class="control-row"><span><b>Card status</b><small>Ready to use</small></span><Badge>ACTIVE</Badge></div><Button class="secondary" @click="api.post('/cards/demo/block')">Temporarily block card</Button><Button class="secondary">View PIN</Button></div></div>
    </template>

    <template v-else-if="route.name === 'loans'">
      <div class="metric-grid"><div><span>Outstanding balance</span><b>{{ money(18420) }}</b><small>Personal loan</small></div><div><span>Next payment</span><b>{{ money(642.18) }}</b><small>Due July 15</small></div><div><span>Interest rate</span><b>6.40%</b><small>Fixed APR</small></div></div><Card><div class="section-title"><div><p class="eyebrow">ACTIVE FACILITY</p><h2>Personal loan</h2></div><Badge>ON TRACK</Badge></div><div class="loan-progress"><i></i></div><div class="confirm-row"><span>Repaid</span><b>42%</b></div><Button>Make a payment</Button></Card>
    </template>

    <template v-else-if="route.name === 'statements'">
      <div class="panel"><div class="section-title"><div><h2>Documents</h2><p class="muted">Official account records, ready when you need them.</p></div><Select model-value="2026" :options="['2026','2025','2024']" /></div><Table><thead><tr><th>Statement</th><th>Account</th><th>Period</th><th></th></tr></thead><tbody><tr v-for="month in ['June','May','April','March']" :key="month"><td><b>{{ month }} 2026</b></td><td>Premier Checking •4821</td><td>Monthly</td><td><button class="table-action"><Download :size="17" /> PDF</button></td></tr></tbody></Table></div>
    </template>

    <template v-else>
      <div class="settings-grid"><section class="panel"><h2>Language & region</h2><p class="muted">Choose how Aurelia appears to you.</p><Label>Display language</Label><Select :model-value="locale" :options="[{label:'English',value:'en'},{label:'فارسی',value:'fa'}]" @update:model-value="setLocale" /><Label>Time zone</Label><Select model-value="UTC+03:30" :options="['UTC+03:30','UTC','UTC-05:00']" /></section><section class="panel"><h2>Security</h2><div class="control-row"><span><b>Two-step verification</b><small>Enabled via authenticator</small></span><Badge>ON</Badge></div><div class="control-row"><span><b>Login alerts</b><small>Email and push notifications</small></span><Badge>ON</Badge></div><Button class="secondary">Review security</Button></section></div>
    </template>
  </AppLayout>
</template>
