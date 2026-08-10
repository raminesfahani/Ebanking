<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { money } from '@/lib/utils'
import { useAuthStore } from '@/stores/auth'
import AppLayout from '@/components/AppLayout.vue'
import { Button, Card, Input, Label, Select, Badge, Table, Textarea, Separator } from '@/components/ui'
import {
  ArrowUpRight,
  ArrowDownLeft,
  Plus,
  CreditCard,
  Download,
  Check,
  ShieldCheck,
  Landmark,
  ChevronRight,
  WalletCards,
  RefreshCw,
} from 'lucide-vue-next'

type Row = Record<string, unknown>

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const { locale, t } = useI18n()

const loading = ref(false)
const busy = ref(false)
const message = ref('')
const error = ref('')

const accounts = ref<Row[]>([])
const cards = ref<Row[]>([])
const loans = ref<Row[]>([])
const statements = ref<Row[]>([])
const activity = ref<Row[]>([])

const showOpenAccount = ref(false)
const accountType = ref('0')
const currency = ref('USD')

const transferStep = ref(1)
const rail = ref('0')
const sourceAccountId = ref('')
const destination = ref('')
const amount = ref('100')
const transferCurrency = ref('USD')
const note = ref('')
const lastTransferId = ref('')

const issueAccountId = ref('')
const selectedCardId = ref('')

const loanPrincipal = ref('5000')
const loanRate = ref('6.5')
const loanMonths = ref('24')
const showLoanForm = ref(false)

const statementAccountId = ref('')

const timezone = ref(localStorage.getItem('customer_timezone') || 'UTC+03:30')
const loginAlerts = ref(localStorage.getItem('customer_login_alerts') !== '0')
const mfaEnabled = ref(localStorage.getItem('customer_mfa') !== '0')

const accountTypeLabels = ['Current', 'Savings', 'Deposit']
const railLabels = [
  { value: '0', label: 'Aurelia', hint: 'Instant' },
  { value: '1', label: 'SWIFT', hint: 'International' },
  { value: '2', label: 'Iran', hint: 'Local rail' },
]
const loanStatusLabels = ['Applied', 'Approved', 'Disbursed', 'Rejected', 'Repaid']
const cardStatusLabels = ['ACTIVE', 'BLOCKED']

const titles: Record<string, [string, string]> = {
  dashboard: ['Your financial overview', 'A clear view of balances and recent movement.'],
  accounts: ['Accounts', 'Open and manage your banking products.'],
  transfer: ['Move money', 'Transfer between accounts with monitored rails.'],
  cards: ['Cards', 'Issue, block, and manage debit cards.'],
  loans: ['Loans', 'Apply for credit and track applications.'],
  statements: ['Statements', 'Download official account activity.'],
  settings: ['Preferences', 'Language, region, and security controls.'],
}

const heading = computed(() => titles[String(route.name)] || titles.dashboard)

const accountOptions = computed(() =>
  accounts.value.map((a) => ({
    value: String(a.id),
    label: `${accountTypeLabels[Number(a.type)] || 'Account'} · ${String(a.currency || 'USD')} · ${money(Number(a.projectedBalance || 0), String(a.currency || 'USD'))}`,
  })),
)

const totalBalance = computed(() =>
  accounts.value.reduce((sum, a) => sum + Number(a.projectedBalance || 0), 0),
)

const primaryCurrency = computed(() => String(accounts.value[0]?.currency || 'USD'))

function ibanTail(iban: unknown) {
  const s = String(iban || '')
  return s.slice(-4) || '····'
}

function setNotice(text: string, isError = false) {
  if (isError) {
    error.value = text
    message.value = ''
  } else {
    message.value = text
    error.value = ''
  }
}

async function ensureProfile() {
  if (!auth.customerId) await auth.ensureCustomerProfile()
}

async function loadAccounts() {
  await ensureProfile()
  const { data } = await api.get('/accounts', { params: { customerId: auth.customerId } })
  accounts.value = Array.isArray(data) ? data : []
  if (!sourceAccountId.value && accounts.value[0]) sourceAccountId.value = String(accounts.value[0].id)
  if (!issueAccountId.value && accounts.value[0]) issueAccountId.value = String(accounts.value[0].id)
  if (!statementAccountId.value && accounts.value[0]) statementAccountId.value = String(accounts.value[0].id)
  if (!transferCurrency.value && accounts.value[0]) transferCurrency.value = String(accounts.value[0].currency || 'USD')
}

async function loadActivity() {
  activity.value = []
  const sample = accounts.value.slice(0, 3)
  const lines: Row[] = []
  await Promise.all(
    sample.map(async (account) => {
      try {
        const { data } = await api.get(`/statements/${account.id}`)
        const rows = Array.isArray(data) ? data : []
        rows.forEach((row: Row) => {
          lines.push({
            ...row,
            accountLabel: accountTypeLabels[Number(account.type)] || 'Account',
            currency: row.currency || account.currency,
          })
        })
      } catch {
        /* empty */
      }
    }),
  )
  activity.value = lines
    .sort((a, b) => String(b.bookingDate || '').localeCompare(String(a.bookingDate || '')))
    .slice(0, 8)
}

async function loadCards() {
  const { data } = await api.get('/cards')
  const all = Array.isArray(data) ? data : []
  const accountIds = new Set(accounts.value.map((a) => String(a.id)))
  cards.value = all.filter((c) => accountIds.has(String(c.accountId)))
  if (!selectedCardId.value && cards.value[0]) selectedCardId.value = String(cards.value[0].id)
}

async function loadLoans() {
  await ensureProfile()
  const { data } = await api.get('/loans', { params: { customerId: auth.customerId } })
  loans.value = Array.isArray(data) ? data : []
}

async function loadStatements() {
  statements.value = []
  if (!statementAccountId.value) return
  const { data } = await api.get(`/statements/${statementAccountId.value}`)
  statements.value = Array.isArray(data) ? data : []
}

async function refresh() {
  loading.value = true
  error.value = ''
  try {
    await loadAccounts()
    const name = String(route.name)
    if (name === 'dashboard') await loadActivity()
    if (name === 'cards' || name === 'dashboard') await loadCards()
    if (name === 'loans') await loadLoans()
    if (name === 'statements') await loadStatements()
  } catch (e: unknown) {
    setNotice(e instanceof Error ? e.message : 'Unable to load banking data.', true)
  } finally {
    loading.value = false
  }
}

async function openAccount() {
  busy.value = true
  try {
    await ensureProfile()
    await api.post('/accounts', {
      customerId: auth.customerId,
      type: Number(accountType.value),
      currency: currency.value,
    })
    showOpenAccount.value = false
    setNotice('Account opened successfully.')
    await loadAccounts()
  } catch {
    setNotice('Could not open account.', true)
  } finally {
    busy.value = false
  }
}

async function advanceSaga(id: string) {
  for (let i = 0; i < 4; i++) {
    const { data } = await api.post(`/payments/${id}/advance`)
    if (Number(data?.state) >= 4) break
  }
}

async function sendTransfer() {
  busy.value = true
  try {
    if (!sourceAccountId.value || !destination.value) throw new Error('Select source and destination.')
    const { data } = await api.post('/payments', {
      source: sourceAccountId.value,
      destination: destination.value.trim(),
      amount: Number(amount.value),
      currency: transferCurrency.value,
      rail: Number(rail.value),
    })
    lastTransferId.value = String(data.id)
    await advanceSaga(lastTransferId.value)
    transferStep.value = 3
    setNotice('Transfer submitted and advanced through the payment saga.')
    await loadAccounts()
  } catch {
    setNotice('Transfer failed. Check accounts, amount, and try again.', true)
  } finally {
    busy.value = false
  }
}

async function issueCard() {
  busy.value = true
  try {
    if (!issueAccountId.value) throw new Error('Select an account.')
    const { data } = await api.post('/cards', { accountId: issueAccountId.value })
    selectedCardId.value = String(data.id)
    setNotice('Card issued.')
    await loadCards()
  } catch {
    setNotice('Could not issue card.', true)
  } finally {
    busy.value = false
  }
}

async function toggleCard(card: Row) {
  busy.value = true
  try {
    const id = String(card.id)
    const blocked = Number(card.status) === 1
    await api.post(`/cards/${id}/${blocked ? 'unblock' : 'block'}`)
    setNotice(blocked ? 'Card unblocked.' : 'Card blocked.')
    await loadCards()
  } catch {
    setNotice('Card status update failed.', true)
  } finally {
    busy.value = false
  }
}

async function applyLoan() {
  busy.value = true
  try {
    await ensureProfile()
    await api.post('/loans', {
      customerId: auth.customerId,
      principal: Number(loanPrincipal.value),
      rate: Number(loanRate.value),
      months: Number(loanMonths.value),
    })
    showLoanForm.value = false
    setNotice('Loan application submitted.')
    await loadLoans()
  } catch {
    setNotice('Could not submit loan application.', true)
  } finally {
    busy.value = false
  }
}

function downloadCsv() {
  if (!statements.value.length) {
    setNotice('No statement lines to download.', true)
    return
  }
  const header = ['bookingDate', 'description', 'debit', 'credit', 'balance', 'currency']
  const rows = statements.value.map((s) =>
    [
      s.bookingDate,
      `"${String(s.description || '').replace(/"/g, '""')}"`,
      s.debit,
      s.credit,
      s.balance,
      s.currency,
    ].join(','),
  )
  const blob = new Blob([[header.join(','), ...rows].join('\n')], { type: 'text/csv;charset=utf-8' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = `statement-${statementAccountId.value || 'account'}.csv`
  a.click()
  URL.revokeObjectURL(url)
  setNotice('CSV download started.')
}

function setLocale(value: string | number) {
  const next = String(value)
  locale.value = next
  localStorage.setItem('locale', next)
  document.documentElement.dir = next === 'fa' ? 'rtl' : 'ltr'
}

function setTimezone(value: string | number) {
  timezone.value = String(value)
  localStorage.setItem('customer_timezone', timezone.value)
  setNotice('Time zone saved.')
}

function toggleMfa() {
  mfaEnabled.value = !mfaEnabled.value
  localStorage.setItem('customer_mfa', mfaEnabled.value ? '1' : '0')
  setNotice(mfaEnabled.value ? 'Two-step verification enabled.' : 'Two-step verification disabled.')
}

function toggleAlerts() {
  loginAlerts.value = !loginAlerts.value
  localStorage.setItem('customer_login_alerts', loginAlerts.value ? '1' : '0')
  setNotice(loginAlerts.value ? 'Login alerts enabled.' : 'Login alerts disabled.')
}

function go(path: string) {
  router.push(path)
}

function resetTransfer() {
  transferStep.value = 1
  note.value = ''
  lastTransferId.value = ''
}

const selectedCard = computed(() => cards.value.find((c) => String(c.id) === selectedCardId.value) || cards.value[0] || null)

const outstandingLoans = computed(() =>
  loans.value.filter((l) => [0, 1, 2].includes(Number(l.status))),
)

watch(
  () => route.name,
  () => {
    message.value = ''
    error.value = ''
    void refresh()
  },
)

watch(statementAccountId, () => {
  if (String(route.name) === 'statements') void loadStatements()
})

onMounted(() => {
  document.documentElement.dir = locale.value === 'fa' ? 'rtl' : 'ltr'
  void refresh()
})
</script>

<template>
  <AppLayout>
    <div class="mb-8 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div class="animate-in">
        <p class="text-xs font-bold tracking-[0.18em] text-muted-foreground">
          {{ route.name === 'dashboard' ? t('welcome') : 'PRIVATE BANKING' }}
        </p>
        <h1 class="mt-1 font-display text-4xl">{{ heading[0] }}</h1>
        <p class="mt-1 max-w-xl text-sm text-muted-foreground">{{ heading[1] }}</p>
      </div>
      <div class="flex flex-wrap gap-2">
        <Button variant="outline" size="sm" :disabled="loading" @click="refresh">
          <RefreshCw :size="15" :class="{ 'animate-spin': loading }" /> Refresh
        </Button>
        <Button v-if="route.name === 'accounts'" @click="showOpenAccount = !showOpenAccount">
          <Plus :size="16" /> Open account
        </Button>
        <Button v-if="route.name === 'loans'" @click="showLoanForm = !showLoanForm">
          <Plus :size="16" /> Apply
        </Button>
      </div>
    </div>

    <div
      v-if="message"
      class="mb-4 flex items-center gap-2 rounded-xl bg-accent px-4 py-3 text-sm text-accent-foreground animate-in"
    >
      <Check :size="16" /> {{ message }}
    </div>
    <div
      v-if="error"
      class="mb-4 rounded-xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive animate-in"
    >
      {{ error }}
    </div>

    <!-- Dashboard -->
    <template v-if="route.name === 'dashboard'">
      <section class="hero-gradient relative overflow-hidden rounded-3xl p-7 text-primary-foreground shadow-lg animate-in sm:p-9">
        <div class="pointer-events-none absolute -end-16 -top-20 h-72 w-72 rounded-full border border-white/10" />
        <div class="relative z-10 flex flex-col gap-8 lg:flex-row lg:items-end lg:justify-between">
          <div>
            <p class="text-sm text-white/70">{{ t('available') }}</p>
            <strong class="mt-1 block font-display text-4xl sm:text-5xl">
              {{ money(totalBalance, primaryCurrency) }}
            </strong>
            <span class="mt-2 block text-xs text-white/55">
              Across {{ accounts.length }} account{{ accounts.length === 1 ? '' : 's' }}
              · {{ loading ? 'Updating…' : 'Updated just now' }}
            </span>
          </div>
          <div class="flex flex-wrap gap-2">
            <button
              type="button"
              class="grid min-w-24 place-items-center gap-1 rounded-xl border border-white/20 bg-white/10 px-4 py-3 text-xs font-semibold backdrop-blur hover:bg-white/15"
              @click="go('/transfer')"
            >
              <ArrowUpRight :size="18" /> Send
            </button>
            <button
              type="button"
              class="grid min-w-24 place-items-center gap-1 rounded-xl border border-white/20 bg-white/10 px-4 py-3 text-xs font-semibold backdrop-blur hover:bg-white/15"
              @click="go('/transfer')"
            >
              <ArrowDownLeft :size="18" /> Request
            </button>
            <button
              type="button"
              class="grid min-w-24 place-items-center gap-1 rounded-xl border border-white/20 bg-white/10 px-4 py-3 text-xs font-semibold backdrop-blur hover:bg-white/15"
              @click="go('/cards')"
            >
              <CreditCard :size="18" /> Cards
            </button>
          </div>
        </div>
      </section>

      <div class="mt-5 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        <Card
          v-for="account in accounts.slice(0, 3)"
          :key="String(account.id)"
          class="border-b-2 border-b-[var(--ring)] p-5 animate-in animate-in-delay"
        >
          <span class="text-xs text-muted-foreground">{{ accountTypeLabels[Number(account.type)] || 'Account' }}</span>
          <b class="mt-2 block font-display text-2xl font-normal">
            {{ money(Number(account.projectedBalance || 0), String(account.currency || 'USD')) }}
          </b>
          <small class="text-xs text-muted-foreground">•••• {{ ibanTail(account.iban) }} · {{ account.currency }}</small>
        </Card>
        <Card v-if="!accounts.length" class="p-5 sm:col-span-2 xl:col-span-3">
          <p class="text-sm text-muted-foreground">No accounts yet. Open your first account to get started.</p>
          <Button class="mt-4" @click="go('/accounts')"><Plus :size="16" /> Open account</Button>
        </Card>
      </div>

      <div class="mt-5 grid gap-4 lg:grid-cols-[1.7fr_1fr]">
        <Card class="p-6 animate-in">
          <div class="mb-2 flex items-start justify-between gap-3">
            <div>
              <p class="text-xs font-bold tracking-[0.16em] text-muted-foreground">RECENT</p>
              <h2 class="font-display text-2xl">Activity</h2>
            </div>
            <a href="/statements" class="text-xs font-semibold" @click.prevent="go('/statements')">View all</a>
          </div>
          <div v-if="!activity.length" class="py-8 text-sm text-muted-foreground">
            No statement activity yet. Transfers and ledger postings will appear here.
          </div>
          <div
            v-for="(item, idx) in activity"
            :key="`${item.id || idx}`"
            class="grid grid-cols-[40px_1fr_auto] items-center gap-3 border-t border-border py-3.5"
          >
            <span class="grid h-9 w-9 place-items-center rounded-full bg-muted text-foreground">
              <ArrowUpRight :size="16" />
            </span>
            <div>
              <b class="block text-sm">{{ item.description || 'Movement' }}</b>
              <small class="text-xs text-muted-foreground">
                {{ item.accountLabel }} · {{ item.bookingDate ? new Date(String(item.bookingDate)).toLocaleDateString() : '—' }}
              </small>
            </div>
            <strong class="text-sm" :class="Number(item.credit) > 0 ? 'text-success' : ''">
              {{ Number(item.credit) > 0 ? '+' : '-' }}{{ money(Number(item.credit || item.debit || 0), String(item.currency || 'USD')) }}
            </strong>
          </div>
        </Card>

        <Card class="flex flex-col justify-center bg-gradient-to-br from-accent/60 to-card p-6 animate-in animate-in-delay">
          <p class="text-xs font-bold tracking-[0.16em] text-muted-foreground">AURELIA INSIGHT</p>
          <Landmark class="my-4 text-[var(--ring)]" :size="34" />
          <h2 class="font-display text-2xl">Your cash is working for you.</h2>
          <p class="mt-2 text-sm text-muted-foreground">
            {{ accounts.length }} live product{{ accounts.length === 1 ? '' : 's' }} across your private banking profile.
          </p>
          <a href="/accounts" class="mt-5 inline-flex items-center gap-1 text-xs font-bold" @click.prevent="go('/accounts')">
            View accounts <ChevronRight :size="16" />
          </a>
        </Card>
      </div>
    </template>

    <!-- Accounts -->
    <template v-else-if="route.name === 'accounts'">
      <Card v-if="showOpenAccount" class="mb-5 p-6 animate-in">
        <h2 class="font-display text-2xl">Open a new account</h2>
        <p class="mt-1 text-sm text-muted-foreground">Choose the product that fits your goals.</p>
        <div class="mt-2 grid gap-4 sm:grid-cols-2">
          <div>
            <Label>Account type</Label>
            <Select
              v-model="accountType"
              :options="[
                { label: 'Current', value: '0' },
                { label: 'Savings', value: '1' },
                { label: 'Deposit', value: '2' },
              ]"
            />
          </div>
          <div>
            <Label>Currency</Label>
            <Select v-model="currency" :options="['USD', 'EUR', 'GBP', 'IRR']" />
          </div>
        </div>
        <Button class="mt-5" :disabled="busy" @click="openAccount">Submit request</Button>
      </Card>

      <div class="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        <Card v-for="account in accounts" :key="String(account.id)" class="p-6 animate-in">
          <div class="flex items-start justify-between">
            <span class="grid h-10 w-10 place-items-center rounded-full bg-muted">
              <WalletCards :size="18" />
            </span>
            <Badge :variant="account.isClosed ? 'danger' : 'success'">
              {{ account.isClosed ? 'CLOSED' : 'ACTIVE' }}
            </Badge>
          </div>
          <h2 class="mt-5 font-display text-2xl">{{ accountTypeLabels[Number(account.type)] || 'Account' }}</h2>
          <strong class="mt-2 block font-display text-3xl font-normal">
            {{ money(Number(account.projectedBalance || 0), String(account.currency || 'USD')) }}
          </strong>
          <small class="mt-1 block text-xs text-muted-foreground">IBAN ···· {{ ibanTail(account.iban) }}</small>
          <Separator />
          <button
            type="button"
            class="inline-flex items-center gap-1 text-xs font-bold text-primary"
            @click="statementAccountId = String(account.id); go('/statements')"
          >
            View statements <ChevronRight :size="16" />
          </button>
        </Card>
        <Card v-if="!accounts.length && !loading" class="p-6 md:col-span-2 xl:col-span-3">
          <p class="text-sm text-muted-foreground">You have no accounts yet.</p>
        </Card>
      </div>
    </template>

    <!-- Transfer -->
    <template v-else-if="route.name === 'transfer'">
      <div class="grid gap-6 lg:grid-cols-[minmax(0,680px)_280px]">
        <Card class="p-6 sm:p-8 animate-in">
          <div class="mb-6 flex items-center gap-2">
            <span
              v-for="n in 3"
              :key="n"
              class="grid h-7 w-7 place-items-center rounded-full border text-xs font-bold"
              :class="transferStep >= n ? 'border-primary bg-primary text-primary-foreground' : 'border-border text-muted-foreground'"
            >{{ n }}</span>
            <i class="mx-1 h-px flex-1 bg-border" />
          </div>

          <template v-if="transferStep === 1">
            <h2 class="font-display text-2xl">Transfer details</h2>
            <Label>Payment rail</Label>
            <div class="grid gap-2 sm:grid-cols-3">
              <button
                v-for="r in railLabels"
                :key="r.value"
                type="button"
                class="rounded-xl border px-3 py-3 text-start"
                :class="rail === r.value ? 'border-primary ring-1 ring-primary' : 'border-border'"
                @click="rail = r.value"
              >
                <b class="block text-sm">{{ r.label }}</b>
                <small class="text-[11px] text-muted-foreground">{{ r.hint }}</small>
              </button>
            </div>
            <Label>From account</Label>
            <Select v-model="sourceAccountId" :options="accountOptions" />
            <Label>Destination account id</Label>
            <Input v-model="destination" placeholder="GUID of destination account" />
            <Label>Amount</Label>
            <div class="flex">
              <Select v-model="transferCurrency" class="w-28 rounded-e-none" :options="['USD', 'EUR', 'GBP', 'IRR']" />
              <Input v-model="amount" type="number" class="rounded-s-none border-s-0" />
            </div>
            <Label>Payment note (optional)</Label>
            <Textarea v-model="note" placeholder="Visible in your records" />
            <Button class="mt-5 w-full" @click="transferStep = 2">
              Review transfer <ChevronRight :size="18" />
            </Button>
          </template>

          <template v-else-if="transferStep === 2">
            <h2 class="font-display text-2xl">Confirm your transfer</h2>
            <p class="mt-1 text-sm text-muted-foreground">Review carefully. Transfers may not be reversible.</p>
            <div class="mt-4 space-y-0 text-sm">
              <div class="flex justify-between border-b border-border py-3"><span>From</span><b>{{ sourceAccountId.slice(0, 8) }}…</b></div>
              <div class="flex justify-between border-b border-border py-3"><span>To</span><b>{{ destination.slice(0, 8) }}…</b></div>
              <div class="flex justify-between border-b border-border py-3"><span>Rail</span><b>{{ railLabels.find(r => r.value === rail)?.label }}</b></div>
              <div class="flex justify-between border-b border-border py-3"><span>They receive</span><b>{{ money(Number(amount || 0), transferCurrency) }}</b></div>
              <div class="flex justify-between border-b border-border py-3"><span>Fee</span><b>$0.00</b></div>
            </div>
            <div class="mt-4 flex items-center gap-2 rounded-xl bg-accent px-3 py-2.5 text-xs text-accent-foreground">
              <ShieldCheck :size="16" /> Protected by transaction monitoring
            </div>
            <div class="mt-5 flex gap-2">
              <Button variant="secondary" class="flex-1" @click="transferStep = 1">Back</Button>
              <Button class="flex-1" :disabled="busy" @click="sendTransfer">Confirm and send</Button>
            </div>
          </template>

          <template v-else>
            <div class="py-10 text-center">
              <span class="mx-auto grid h-14 w-14 place-items-center rounded-full bg-accent text-accent-foreground">
                <Check :size="22" />
              </span>
              <h2 class="mt-5 font-display text-2xl">Transfer submitted</h2>
              <p class="mt-2 text-sm text-muted-foreground">
                {{ money(Number(amount || 0), transferCurrency) }} is processing
                <span v-if="lastTransferId"> · {{ lastTransferId.slice(0, 8) }}…</span>
              </p>
              <Button class="mt-6" @click="resetTransfer">Make another transfer</Button>
            </div>
          </template>
        </Card>

        <aside class="rounded-2xl border border-border bg-card/60 p-6 text-sm text-muted-foreground animate-in animate-in-delay">
          <ShieldCheck class="text-[var(--ring)]" :size="28" />
          <h3 class="mt-4 font-display text-xl text-foreground">Transfer with confidence</h3>
          <p class="mt-2 leading-relaxed">
            Payments move through the saga (risk check → reserve → post → complete). Unusual activity may be held for review.
          </p>
        </aside>
      </div>
    </template>

    <!-- Cards -->
    <template v-else-if="route.name === 'cards'">
      <div class="mb-5 grid gap-3 sm:grid-cols-[1fr_auto] sm:items-end">
        <div>
          <Label>Issue card for account</Label>
          <Select v-model="issueAccountId" :options="accountOptions" />
        </div>
        <Button class="mt-4 sm:mt-0" :disabled="busy || !issueAccountId" @click="issueCard">
          <Plus :size="16" /> Issue card
        </Button>
      </div>

      <div v-if="!cards.length" class="rounded-2xl border border-dashed border-border p-8 text-sm text-muted-foreground">
        No cards on your accounts yet. Issue one to get started.
      </div>

      <div v-else class="grid gap-6 lg:grid-cols-[430px_1fr]">
        <div class="space-y-3">
          <button
            v-for="card in cards"
            :key="String(card.id)"
            type="button"
            class="hero-gradient relative aspect-[1.58] w-full overflow-hidden rounded-2xl p-7 text-start text-primary-foreground shadow-xl transition-transform hover:-translate-y-0.5"
            :class="{ 'ring-2 ring-ring': selectedCard && String(selectedCard.id) === String(card.id) }"
            @click="selectedCardId = String(card.id)"
          >
            <div class="flex items-center justify-between text-xs tracking-[0.16em]">
              <span class="inline-flex items-center gap-2 font-semibold">AURELIA <Landmark :size="16" /></span>
              <Badge variant="secondary">{{ cardStatusLabels[Number(card.status)] || 'CARD' }}</Badge>
            </div>
            <div class="mt-10 h-8 w-11 rounded-md bg-gradient-to-br from-amber-200 to-amber-500/80" />
            <strong class="mt-8 block text-xl tracking-[0.18em]">{{ card.maskedPan || '•••• ••••' }}</strong>
            <div class="mt-4 flex justify-between text-[10px] tracking-[0.14em] text-white/70">
              <span>{{ auth.displayName.toUpperCase() }}</span>
              <span>{{ String(card.accountId || '').slice(0, 8) }}</span>
            </div>
          </button>
        </div>

        <Card v-if="selectedCard" class="p-6 animate-in">
          <h2 class="font-display text-2xl">Debit card</h2>
          <p class="mt-1 text-sm text-muted-foreground">Connected to account {{ String(selectedCard.accountId).slice(0, 8) }}…</p>
          <div class="mt-5 flex items-center justify-between border-b border-border py-3 text-sm">
            <span>
              <b class="block">Card status</b>
              <small class="text-muted-foreground">{{ Number(selectedCard.status) === 1 ? 'Temporarily blocked' : 'Ready to use' }}</small>
            </span>
            <Badge :variant="Number(selectedCard.status) === 1 ? 'danger' : 'success'">
              {{ cardStatusLabels[Number(selectedCard.status)] }}
            </Badge>
          </div>
          <Button variant="secondary" class="mt-4 w-full" :disabled="busy" @click="toggleCard(selectedCard)">
            {{ Number(selectedCard.status) === 1 ? 'Unblock card' : 'Temporarily block card' }}
          </Button>
          <Button variant="outline" class="mt-2 w-full" @click="go('/accounts')">View linked accounts</Button>
        </Card>
      </div>
    </template>

    <!-- Loans -->
    <template v-else-if="route.name === 'loans'">
      <div class="mb-5 grid gap-3 sm:grid-cols-3">
        <Card class="p-5">
          <span class="text-xs text-muted-foreground">Outstanding applications</span>
          <b class="mt-2 block font-display text-2xl font-normal">{{ outstandingLoans.length }}</b>
          <small class="text-xs text-muted-foreground">Active pipeline</small>
        </Card>
        <Card class="p-5">
          <span class="text-xs text-muted-foreground">Total principal</span>
          <b class="mt-2 block font-display text-2xl font-normal">
            {{ money(loans.reduce((s, l) => s + Number(l.principal || 0), 0)) }}
          </b>
          <small class="text-xs text-muted-foreground">Across all loans</small>
        </Card>
        <Card class="p-5">
          <span class="text-xs text-muted-foreground">Next installment</span>
          <b class="mt-2 block font-display text-2xl font-normal">
            {{ money(Number(outstandingLoans[0]?.installmentAmount || 0)) }}
          </b>
          <small class="text-xs text-muted-foreground">Estimated monthly</small>
        </Card>
      </div>

      <Card v-if="showLoanForm" class="mb-5 p-6 animate-in">
        <h2 class="font-display text-2xl">Apply for a loan</h2>
        <div class="mt-2 grid gap-4 sm:grid-cols-3">
          <div>
            <Label>Principal</Label>
            <Input v-model="loanPrincipal" type="number" />
          </div>
          <div>
            <Label>Annual rate %</Label>
            <Input v-model="loanRate" type="number" />
          </div>
          <div>
            <Label>Term (months)</Label>
            <Input v-model="loanMonths" type="number" />
          </div>
        </div>
        <Button class="mt-5" :disabled="busy" @click="applyLoan">Submit application</Button>
      </Card>

      <div class="grid gap-4">
        <Card v-for="loan in loans" :key="String(loan.id)" class="p-6">
          <div class="flex items-start justify-between gap-3">
            <div>
              <p class="text-xs font-bold tracking-[0.14em] text-muted-foreground">FACILITY</p>
              <h2 class="font-display text-2xl">{{ money(Number(loan.principal || 0)) }}</h2>
            </div>
            <Badge>{{ loanStatusLabels[Number(loan.status)] || 'LOAN' }}</Badge>
          </div>
          <div class="mt-4 h-2 overflow-hidden rounded-full bg-muted">
            <i
              class="block h-full rounded-full bg-[var(--ring)]"
              :style="{ width: `${Math.min(100, (Number(loan.status) + 1) * 25)}%` }"
            />
          </div>
          <div class="mt-3 flex flex-wrap justify-between gap-2 text-sm">
            <span class="text-muted-foreground">{{ loan.termMonths }} months · {{ loan.annualRate }}% APR</span>
            <b>{{ money(Number(loan.installmentAmount || 0)) }} / mo</b>
          </div>
        </Card>
        <Card v-if="!loans.length && !loading" class="p-6">
          <p class="text-sm text-muted-foreground">No loan applications yet.</p>
        </Card>
      </div>
    </template>

    <!-- Statements -->
    <template v-else-if="route.name === 'statements'">
      <Card class="p-6 animate-in">
        <div class="mb-4 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <h2 class="font-display text-2xl">Documents</h2>
            <p class="text-sm text-muted-foreground">Official account records, ready when you need them.</p>
          </div>
          <div class="flex flex-wrap items-end gap-2">
            <div class="min-w-56 flex-1">
              <Label>Account</Label>
              <Select v-model="statementAccountId" :options="accountOptions" />
            </div>
            <Button variant="secondary" :disabled="!statements.length" @click="downloadCsv">
              <Download :size="16" /> CSV
            </Button>
          </div>
        </div>

        <div class="overflow-x-auto">
          <Table>
            <thead>
              <tr class="border-b border-border text-left text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                <th class="px-3 py-3">Date</th>
                <th class="px-3 py-3">Description</th>
                <th class="px-3 py-3">Debit</th>
                <th class="px-3 py-3">Credit</th>
                <th class="px-3 py-3">Balance</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="line in statements" :key="String(line.id)" class="border-b border-border text-sm">
                <td class="px-3 py-3">{{ line.bookingDate ? new Date(String(line.bookingDate)).toLocaleDateString() : '—' }}</td>
                <td class="px-3 py-3"><b>{{ line.description || 'Entry' }}</b></td>
                <td class="px-3 py-3">{{ Number(line.debit) ? money(Number(line.debit), String(line.currency || 'USD')) : '—' }}</td>
                <td class="px-3 py-3">{{ Number(line.credit) ? money(Number(line.credit), String(line.currency || 'USD')) : '—' }}</td>
                <td class="px-3 py-3">{{ money(Number(line.balance || 0), String(line.currency || 'USD')) }}</td>
              </tr>
              <tr v-if="!statements.length">
                <td colspan="5" class="px-3 py-8 text-sm text-muted-foreground">
                  {{ statementAccountId ? 'No statement lines for this account.' : 'Select an account to load statements.' }}
                </td>
              </tr>
            </tbody>
          </Table>
        </div>
      </Card>
    </template>

    <!-- Settings -->
    <template v-else>
      <div class="grid gap-4 md:grid-cols-2">
        <Card class="p-6 animate-in">
          <h2 class="font-display text-2xl">Language & region</h2>
          <p class="mt-1 text-sm text-muted-foreground">Choose how Aurelia appears to you.</p>
          <Label>Display language</Label>
          <Select
            :model-value="locale"
            :options="[
              { label: 'English', value: 'en' },
              { label: 'فارسی', value: 'fa' },
            ]"
            @update:model-value="setLocale"
          />
          <Label>Time zone</Label>
          <Select
            :model-value="timezone"
            :options="['UTC+03:30', 'UTC', 'UTC-05:00', 'UTC+01:00']"
            @update:model-value="setTimezone"
          />
        </Card>

        <Card class="p-6 animate-in animate-in-delay">
          <h2 class="font-display text-2xl">Security</h2>
          <div class="mt-4 flex items-center justify-between border-b border-border py-3 text-sm">
            <span>
              <b class="block">Two-step verification</b>
              <small class="text-muted-foreground">Authenticator or MFA challenge</small>
            </span>
            <Badge :variant="mfaEnabled ? 'success' : 'secondary'">{{ mfaEnabled ? 'ON' : 'OFF' }}</Badge>
          </div>
          <div class="flex items-center justify-between border-b border-border py-3 text-sm">
            <span>
              <b class="block">Login alerts</b>
              <small class="text-muted-foreground">Email notifications on sign-in</small>
            </span>
            <Badge :variant="loginAlerts ? 'success' : 'secondary'">{{ loginAlerts ? 'ON' : 'OFF' }}</Badge>
          </div>
          <div class="mt-4 flex flex-wrap gap-2">
            <Button variant="secondary" @click="toggleMfa">
              {{ mfaEnabled ? 'Disable MFA' : 'Enable MFA' }}
            </Button>
            <Button variant="outline" @click="toggleAlerts">
              {{ loginAlerts ? 'Mute alerts' : 'Enable alerts' }}
            </Button>
          </div>
        </Card>
      </div>
    </template>
  </AppLayout>
</template>
