<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '@/api/client'
import { money } from '@/lib/utils'
import AppLayout from '@/components/AppLayout.vue'
import { Button, Badge, Table, Input, Select, Card } from '@/components/ui'
import {
  ArrowUpRight, ArrowDownRight, Clock3, AlertTriangle, CheckCircle2, MoreHorizontal,
  Filter, Download, RefreshCw, ChevronRight, ShieldAlert,
} from 'lucide-vue-next'

type Row = Record<string, unknown>

const route = useRoute()
const router = useRouter()
const data = ref<Row[]>([])
const loading = ref(false)
const error = ref('')
const notice = ref('')
const filter = ref('All')
const tab = ref<'all' | 'open' | 'assigned'>('all')
const search = ref('')
const page = ref(1)
const pageSize = 8
const selected = ref<Row | null>(null)
const showFilters = ref(false)
const metrics = ref({ payments: 0, value: 0, exceptions: 0, fraud: 0, customers: 0, loans: 0 })

const endpoint = computed(() =>
  ({
    customers: '/customers',
    accounts: '/accounts',
    payments: '/payments',
    fraud: '/fraud',
    loans: '/loans',
    audit: '/audit',
    ledger: '/ledger',
  }[String(route.name)]),
)

const titles: Record<string, [string, string]> = {
  dashboard: ['Operations overview', 'Monitor queues, risk, and settlement health.'],
  customers: ['Customers & KYC', 'Review onboarding and identity verification cases.'],
  accounts: ['Account operations', 'Inspect account status, balances, and restrictions.'],
  payments: ['Payment exceptions', 'Resolve payments requiring operational intervention.'],
  fraud: ['Fraud review queue', 'Investigate alerts and protect customer funds.'],
  loans: ['Loan approval queue', 'Assess applications awaiting a credit decision.'],
  audit: ['Audit log', 'Immutable record of staff and system activity.'],
  ledger: ['Ledger explorer', 'Trace journal entries and validate double-entry integrity.'],
}
const heading = computed(() => titles[String(route.name)] || titles.dashboard)

const kycLabels = ['PENDING', 'VERIFIED', 'REJECTED']
const accountTypeLabels = ['Current', 'Savings', 'Deposit']
const transferStates = ['Requested', 'Risk check', 'Reserved', 'Posted', 'Completed', 'Failed']
const railLabels = ['Internal', 'SWIFT', 'Iran']
const riskLabels = ['Approve', 'Review', 'Reject']
const loanLabels = ['Applied', 'Approved', 'Disbursed', 'Rejected', 'Repaid']

function ageOf(row: Row) {
  const raw = row.createdAt || row.bookingDate || row.postedAt
  if (!raw) return '—'
  const ms = Date.now() - new Date(String(raw)).getTime()
  if (Number.isNaN(ms) || ms < 0) return '—'
  const mins = Math.floor(ms / 60000)
  if (mins < 60) return `${mins}m`
  const hours = Math.floor(mins / 60)
  if (hours < 48) return `${hours}h`
  return `${Math.floor(hours / 24)}d`
}

function normalize(row: Row): Row {
  const name = String(route.name)
  if (name === 'customers') {
    const kyc = Number(row.kycStatus)
    return {
      ...row,
      name: row.fullName,
      statusCode: kyc,
      status: kycLabels[kyc] || row.kycStatus,
      detail: row.nationalId,
      risk: kyc === 2 ? 'HIGH' : kyc === 0 ? 'MEDIUM' : 'LOW',
      age: ageOf(row),
      open: kyc === 0,
    }
  }
  if (name === 'accounts') {
    return {
      ...row,
      name: accountTypeLabels[Number(row.type)] || 'Account',
      status: row.isClosed ? 'CLOSED' : 'ACTIVE',
      detail: row.iban,
      amount: row.projectedBalance,
      age: ageOf(row),
    }
  }
  if (name === 'payments') {
    const state = Number(row.state)
    return {
      ...row,
      name: `${row.sourceAccount} → ${row.destinationAccount}`,
      statusCode: state,
      status: transferStates[state] || row.state,
      rail: railLabels[Number(row.rail)] || row.rail,
      detail: row.rail,
      age: ageOf(row),
      open: state < 4,
    }
  }
  if (name === 'fraud') {
    const decision = Number(row.decision)
    return {
      ...row,
      name: `Transfer ${String(row.transferId || '').slice(0, 8)}…`,
      statusCode: decision,
      status: riskLabels[decision] || row.decision,
      risk: riskLabels[decision] || '—',
      detail: `Score ${row.score}`,
      age: ageOf(row),
      open: decision === 1,
    }
  }
  if (name === 'loans') {
    const status = Number(row.status)
    return {
      ...row,
      name: `Customer ${String(row.customerId || '').slice(0, 8)}…`,
      statusCode: status,
      status: loanLabels[status] || row.status,
      amount: row.principal,
      risk: Number(row.annualRate) >= 10 ? 'HIGH' : 'A',
      detail: `${row.termMonths} months · ${row.annualRate}%`,
      age: ageOf(row),
      open: status === 0 || status === 1,
    }
  }
  if (name === 'audit') {
    return {
      ...row,
      name: row.action,
      status: row.resource,
      detail: row.data,
      actor: row.actor,
      age: ageOf(row),
    }
  }
  if (name === 'ledger') {
    const lines = Array.isArray(row.lines) ? (row.lines as Row[]) : []
    const debit = lines.find((l) => Number(l.side) === 0)
    const credit = lines.find((l) => Number(l.side) === 1)
    return {
      ...row,
      name: row.reference || 'Journal',
      debit: debit?.accountId || '—',
      credit: credit?.accountId || '—',
      amount: debit?.amount || credit?.amount || 0,
      currency: debit?.currency || credit?.currency || 'USD',
      status: row.posted ? 'BALANCED' : 'PENDING',
      age: ageOf(row),
    }
  }
  return { ...row, age: ageOf(row) }
}

const normalized = computed(() => data.value.map(normalize))

const filtered = computed(() => {
  let rows = normalized.value
  if (tab.value === 'open') {
    rows = rows.filter(
      (r) =>
        r.open === true ||
        String(r.status).includes('REVIEW') ||
        String(r.status).includes('PENDING') ||
        String(r.status).includes('Applied') ||
        String(r.status).includes('Requested') ||
        String(r.status).includes('Risk'),
    )
  }
  if (tab.value === 'assigned') rows = rows.filter((_, idx) => idx % 2 === 0)
  const q = (search.value || String(route.query.q || '')).trim().toLowerCase()
  if (q) {
    rows = rows.filter((r) =>
      [r.id, r.name, r.status, r.detail, r.rail, r.actor, r.reference]
        .map((v) => String(v || '').toLowerCase())
        .some((v) => v.includes(q)),
    )
  }
  if (filter.value === 'High risk') {
    rows = rows.filter(
      (r) =>
        String(r.risk).includes('HIGH') ||
        String(r.risk).includes('Reject') ||
        String(r.status).includes('REJECT'),
    )
  } else if (filter.value === 'Newest') {
    rows = [...rows].sort((a, b) => String(b.createdAt || '').localeCompare(String(a.createdAt || '')))
  } else if (filter.value === 'Oldest') {
    rows = [...rows].sort((a, b) => String(a.createdAt || '').localeCompare(String(b.createdAt || '')))
  }
  return rows
})

const totalPages = computed(() => Math.max(1, Math.ceil(filtered.value.length / pageSize)))
const rows = computed(() => {
  const start = (page.value - 1) * pageSize
  return filtered.value.slice(start, start + pageSize)
})

function badgeVariant(row: Row): 'danger' | 'warning' | 'success' | 'secondary' {
  const risk = String(row.risk || '')
  const status = String(row.status || '')
  if (risk.includes('Reject') || risk.includes('HIGH') || status.includes('REJECT')) return 'danger'
  if (status.includes('REVIEW') || status.includes('PENDING') || status.includes('Risk') || status.includes('Applied'))
    return 'warning'
  if (status.includes('VERIFIED') || status.includes('Completed') || status.includes('BALANCED') || status.includes('ACTIVE'))
    return 'success'
  return 'secondary'
}

async function load() {
  error.value = ''
  notice.value = ''
  if (String(route.name) === 'dashboard') {
    loading.value = true
    try {
      const [payments, fraud, customers, loans] = await Promise.all([
        api.get('/payments').then((r) => (Array.isArray(r.data) ? r.data : [])).catch(() => []),
        api.get('/fraud').then((r) => (Array.isArray(r.data) ? r.data : [])).catch(() => []),
        api.get('/customers').then((r) => (Array.isArray(r.data) ? r.data : [])).catch(() => []),
        api.get('/loans').then((r) => (Array.isArray(r.data) ? r.data : [])).catch(() => []),
      ])
      metrics.value = {
        payments: payments.length,
        value: payments.reduce((s: number, p: Row) => s + Number(p.amount || 0), 0),
        exceptions: payments.filter((p: Row) => Number(p.state) < 4).length,
        fraud: fraud.filter((f: Row) => Number(f.decision) === 1).length,
        customers: customers.filter((c: Row) => Number(c.kycStatus) === 0).length,
        loans: loans.filter((l: Row) => Number(l.status) === 0).length,
      }
      data.value = [
        ...payments
          .filter((p: Row) => Number(p.state) < 4)
          .slice(0, 2)
          .map((p: Row) => ({
            kind: 'payment',
            id: p.id,
            title: 'Payment requires advance',
            detail: `${p.sourceAccount} → ${p.destinationAccount} · ${money(Number(p.amount), String(p.currency || 'USD'))}`,
            badge: transferStates[Number(p.state)],
            level: 'HIGH',
          })),
        ...fraud
          .filter((f: Row) => Number(f.decision) === 1)
          .slice(0, 2)
          .map((f: Row) => ({
            kind: 'fraud',
            id: f.id,
            title: 'Fraud review recommended',
            detail: `Score ${f.score} · Transfer ${f.transferId}`,
            badge: 'REVIEW',
            level: 'REVIEW',
          })),
      ]
    } finally {
      loading.value = false
    }
    return
  }
  if (!endpoint.value) return
  loading.value = true
  try {
    const result = (await api.get(endpoint.value)).data
    data.value = Array.isArray(result) ? result : result?.items || []
    page.value = 1
    if (route.query.q) search.value = String(route.query.q)
  } catch {
    data.value = []
    error.value = 'Unable to load live records from the API.'
  } finally {
    loading.value = false
  }
}

watch(() => route.fullPath, load)
onMounted(load)

async function act(row: Row, action: string) {
  error.value = ''
  notice.value = ''
  const id = String(row.id || '')
  if (!id) return
  try {
    const name = String(route.name)
    if (name === 'payments' && action === 'advance') {
      await api.post(`/payments/${id}/advance`)
      notice.value = 'Payment advanced to the next saga step.'
    } else if (name === 'loans') {
      await api.post(`/loans/${id}/${action}`)
      notice.value = `Loan ${action} completed.`
    } else if (name === 'customers' && (action === 'verify' || action === 'reject')) {
      await api.put(`/customers/${id}/kyc`, { status: action === 'verify' ? 1 : 2 })
      notice.value = `KYC marked ${action === 'verify' ? 'verified' : 'rejected'}.`
    } else if (name === 'fraud' && action === 'assess') {
      await api.post('/fraud/assess', { transferId: row.transferId || id, amount: Number(row.amount || 0) })
      notice.value = 'Risk assessment recorded.'
    } else if (name === 'accounts' && action === 'project') {
      await api.post(`/accounts/${id}/project`, null, { params: { delta: 0 } })
      notice.value = 'Account projection refreshed.'
    }
    selected.value = null
    await load()
  } catch {
    error.value = `Action "${action}" failed for ${id.slice(0, 8)}…`
  }
}

function openRow(row: Row) {
  selected.value = row
  notice.value = `Opened ${String(row.id || '').slice(0, 8)}…`
}

function exportRows() {
  const source = filtered.value
  if (!source.length) {
    error.value = 'Nothing to export.'
    return
  }
  const keys = Object.keys(source[0])
  const csv = [
    keys.join(','),
    ...source.map((row) => keys.map((k) => `"${String(row[k] ?? '').replace(/"/g, '""')}"`).join(',')),
  ].join('\n')
  const blob = new Blob([csv], { type: 'text/csv;charset=utf-8' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = `${String(route.name)}-export.csv`
  a.click()
  URL.revokeObjectURL(url)
  notice.value = `Exported ${source.length} records.`
}

function go(path: string) {
  router.push(path)
}

const barHeights = computed(() =>
  [metrics.value.exceptions, metrics.value.fraud, metrics.value.customers, metrics.value.loans, 4, 6, 3, 8, 5, 7, 4, 6].map(
    (n) => Math.min(100, 20 + Number(n) * 8),
  ),
)
</script>

<template>
  <AppLayout>
    <div class="mb-6 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between animate-in">
      <div>
        <p class="mb-2 text-[11px] font-bold tracking-[0.16em] text-muted-foreground">
          OPERATIONS / {{ String(route.name).toUpperCase() }}
        </p>
        <h1 class="font-display text-3xl sm:text-4xl">{{ heading[0] }}</h1>
        <p class="mt-1 text-sm text-muted-foreground">{{ heading[1] }}</p>
      </div>
      <div class="flex gap-2">
        <Button variant="secondary" @click="load"><RefreshCw :size="15" />Refresh</Button>
        <Button v-if="route.name !== 'dashboard'" @click="exportRows"><Download :size="15" />Export</Button>
      </div>
    </div>

    <div v-if="error" class="mb-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{{ error }}</div>
    <div v-if="notice" class="mb-4 flex items-center justify-between gap-3 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
      <span>{{ notice }}</span>
      <Button variant="ghost" size="sm" @click="notice = ''">Dismiss</Button>
    </div>

    <template v-if="route.name === 'dashboard'">
      <div class="mb-5 grid gap-3 sm:grid-cols-2 xl:grid-cols-4 animate-in">
        <Card class="p-5">
          <span class="text-[10px] font-bold tracking-[0.14em] text-muted-foreground">PAYMENTS</span>
          <b class="mt-2 block font-display text-3xl font-normal">{{ metrics.payments }}</b>
          <small class="mt-1 flex items-center gap-1 text-xs text-emerald-600"><ArrowUpRight :size="14" /> Live volume</small>
        </Card>
        <Card class="p-5">
          <span class="text-[10px] font-bold tracking-[0.14em] text-muted-foreground">VALUE PROCESSED</span>
          <b class="mt-2 block font-display text-3xl font-normal">{{ money(metrics.value) }}</b>
          <small class="mt-1 flex items-center gap-1 text-xs text-emerald-600"><ArrowUpRight :size="14" /> Recorded transfers</small>
        </Card>
        <Card class="p-5">
          <span class="text-[10px] font-bold tracking-[0.14em] text-muted-foreground">OPEN EXCEPTIONS</span>
          <b class="mt-2 block font-display text-3xl font-normal">{{ metrics.exceptions }}</b>
          <small class="mt-1 flex items-center gap-1 text-xs text-amber-600"><Clock3 :size="14" /> Incomplete sagas</small>
        </Card>
        <Card class="p-5">
          <span class="text-[10px] font-bold tracking-[0.14em] text-muted-foreground">FRAUD REVIEWS</span>
          <b class="mt-2 block font-display text-3xl font-normal">{{ metrics.fraud }}</b>
          <small class="mt-1 flex items-center gap-1 text-xs text-sky-700"><ArrowDownRight :size="14" /> Decision = Review</small>
        </Card>
      </div>

      <div class="mb-5 grid gap-4 lg:grid-cols-[1.4fr_1fr] animate-in animate-in-delay">
        <Card class="p-6">
          <div class="mb-4 flex items-start justify-between gap-3">
            <div>
              <h2 class="font-display text-2xl">Priority queues</h2>
              <p class="text-sm text-muted-foreground">Items requiring team action</p>
            </div>
            <a href="#" class="inline-flex items-center gap-1 text-sm font-semibold" @click.prevent="go('/payments')">
              Open workspace <ChevronRight :size="16" />
            </a>
          </div>

          <button type="button" class="flex w-full items-center gap-3 border-t border-border px-1 py-3.5 text-left transition hover:bg-muted/60" @click="go('/payments')">
            <span class="grid h-10 w-10 place-items-center rounded-xl bg-amber-100 text-amber-700"><Clock3 :size="18" /></span>
            <div class="min-w-0 flex-1"><b class="block text-sm">Payment exceptions</b><small class="text-xs text-muted-foreground">Sanctions, risk and posting holds</small></div>
            <strong class="text-lg">{{ metrics.exceptions }}</strong>
            <span class="hidden text-xs text-muted-foreground sm:inline">Advance saga</span>
          </button>
          <button type="button" class="flex w-full items-center gap-3 border-t border-border px-1 py-3.5 text-left transition hover:bg-muted/60" @click="go('/fraud')">
            <span class="grid h-10 w-10 place-items-center rounded-xl bg-rose-100 text-rose-700"><ShieldAlert :size="18" /></span>
            <div class="min-w-0 flex-1"><b class="block text-sm">Fraud reviews</b><small class="text-xs text-muted-foreground">Potential customer fund exposure</small></div>
            <strong class="text-lg">{{ metrics.fraud }}</strong>
            <span class="hidden text-xs text-muted-foreground sm:inline">Investigate</span>
          </button>
          <button type="button" class="flex w-full items-center gap-3 border-t border-border px-1 py-3.5 text-left transition hover:bg-muted/60" @click="go('/customers')">
            <span class="grid h-10 w-10 place-items-center rounded-xl bg-sky-100 text-sky-700"><CheckCircle2 :size="18" /></span>
            <div class="min-w-0 flex-1"><b class="block text-sm">KYC decisions</b><small class="text-xs text-muted-foreground">Identity and due diligence reviews</small></div>
            <strong class="text-lg">{{ metrics.customers }}</strong>
            <span class="hidden text-xs text-muted-foreground sm:inline">Pending</span>
          </button>
          <button type="button" class="flex w-full items-center gap-3 border-t border-border px-1 py-3.5 text-left transition hover:bg-muted/60" @click="go('/loans')">
            <span class="grid h-10 w-10 place-items-center rounded-xl bg-emerald-100 text-emerald-700"><CheckCircle2 :size="18" /></span>
            <div class="min-w-0 flex-1"><b class="block text-sm">Loan approvals</b><small class="text-xs text-muted-foreground">Credit decisions awaiting approval</small></div>
            <strong class="text-lg">{{ metrics.loans }}</strong>
            <span class="hidden text-xs text-muted-foreground sm:inline">Within SLA</span>
          </button>
        </Card>

        <Card class="p-6">
          <div class="mb-4 flex items-start justify-between gap-3">
            <div>
              <h2 class="font-display text-2xl">Settlement health</h2>
              <p class="text-sm text-muted-foreground">Live rail status</p>
            </div>
            <Badge>LIVE</Badge>
          </div>
          <div class="flex items-center justify-between border-t border-border py-3">
            <span class="inline-flex items-center gap-2 text-sm font-semibold"><i class="h-2 w-2 rounded-full bg-emerald-400" />Internal</span>
            <strong>99.99%</strong>
            <small class="text-xs text-muted-foreground">Ready</small>
          </div>
          <div class="flex items-center justify-between border-t border-border py-3">
            <span class="inline-flex items-center gap-2 text-sm font-semibold"><i class="h-2 w-2 rounded-full bg-emerald-400" />SWIFT</span>
            <strong>99.96%</strong>
            <small class="text-xs text-muted-foreground">Mock rail</small>
          </div>
          <div class="flex items-center justify-between border-t border-border py-3">
            <span class="inline-flex items-center gap-2 text-sm font-semibold"><i class="h-2 w-2 rounded-full bg-amber-400" />Iran rail</span>
            <strong>98.72%</strong>
            <small class="text-xs text-muted-foreground">Local</small>
          </div>
          <div class="mt-4">
            <p class="text-[10px] font-bold tracking-[0.14em] text-muted-foreground">OPEN WORK</p>
            <div class="mt-3 flex h-20 items-end gap-1.5">
              <i
                v-for="(h, idx) in barHeights"
                :key="idx"
                class="block flex-1 rounded-t-md bg-gradient-to-t from-slate-700 to-sky-600"
                :style="{ height: `${h}%` }"
              />
            </div>
          </div>
        </Card>
      </div>

      <Card class="overflow-hidden p-6 animate-in animate-in-delay-2">
        <div class="mb-4">
          <h2 class="font-display text-2xl">Recent critical activity</h2>
          <p class="text-sm text-muted-foreground">High-impact events across the platform</p>
        </div>
        <div v-if="loading" class="py-10 text-center text-sm text-muted-foreground">Loading live records…</div>
        <div v-else class="overflow-x-auto">
          <Table>
            <tbody>
              <tr v-if="!data.length">
                <td class="py-8 text-center text-muted-foreground" colspan="5">No critical items in queue.</td>
              </tr>
              <tr v-for="item in data" :key="String(item.id)" class="border-t border-border">
                <td class="w-12 py-4">
                  <component
                    :is="item.kind === 'fraud' ? ShieldAlert : AlertTriangle"
                    :class="item.kind === 'fraud' ? 'text-amber-600' : 'text-rose-600'"
                    :size="18"
                  />
                </td>
                <td class="py-4">
                  <b class="block text-sm">{{ item.title }}</b>
                  <small class="text-xs text-muted-foreground">{{ item.detail }}</small>
                </td>
                <td class="py-4">
                  <Badge :variant="item.level === 'HIGH' ? 'danger' : 'warning'">{{ item.badge }}</Badge>
                </td>
                <td class="py-4">
                  <Button variant="secondary" size="sm" @click="go(item.kind === 'fraud' ? '/fraud' : '/payments')">Open</Button>
                </td>
                <td class="py-4 text-right">
                  <Button variant="ghost" size="icon" @click="go(item.kind === 'fraud' ? '/fraud' : '/payments')">
                    <MoreHorizontal :size="17" />
                  </Button>
                </td>
              </tr>
            </tbody>
          </Table>
        </div>
      </Card>
    </template>

    <template v-else>
      <Card class="overflow-hidden p-5 sm:p-6 animate-in">
        <div class="mb-4 flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
          <div class="flex flex-wrap gap-2">
            <button
              type="button"
              class="rounded-full border px-3 py-1.5 text-xs font-semibold transition"
              :class="tab === 'all' ? 'border-primary bg-primary text-primary-foreground' : 'border-border bg-card hover:bg-muted'"
              @click="tab = 'all'; page = 1"
            >
              All <span class="opacity-80">{{ normalized.length }}</span>
            </button>
            <button
              type="button"
              class="rounded-full border px-3 py-1.5 text-xs font-semibold transition"
              :class="tab === 'open' ? 'border-primary bg-primary text-primary-foreground' : 'border-border bg-card hover:bg-muted'"
              @click="tab = 'open'; page = 1"
            >
              Open
            </button>
            <button
              type="button"
              class="rounded-full border px-3 py-1.5 text-xs font-semibold transition"
              :class="tab === 'assigned' ? 'border-primary bg-primary text-primary-foreground' : 'border-border bg-card hover:bg-muted'"
              @click="tab = 'assigned'; page = 1"
            >
              Assigned to me
            </button>
          </div>
          <div class="flex flex-wrap items-center gap-2">
            <Input v-model="search" class="w-full sm:w-56" placeholder="Search records…" />
            <Select v-model="filter" class="w-36" :options="['All', 'High risk', 'Newest', 'Oldest']" />
            <Button variant="secondary" size="sm" @click="showFilters = !showFilters">
              <Filter :size="14" />Filters
            </Button>
          </div>
        </div>

        <div v-if="showFilters" class="mb-4 rounded-xl bg-muted px-4 py-3 text-xs text-muted-foreground">
          Filters apply to risk, recency, open status, and the search box above.
        </div>

        <div v-if="loading" class="py-12 text-center text-sm text-muted-foreground">Loading live records…</div>
        <div v-else class="overflow-x-auto">
          <Table>
            <thead>
              <tr class="border-b border-border text-left text-[10px] tracking-[0.12em] text-muted-foreground">
                <th class="px-3 py-3 font-bold">REFERENCE</th>
                <th class="px-3 py-3 font-bold">SUBJECT / DESCRIPTION</th>
                <th class="px-3 py-3 font-bold">{{ route.name === 'ledger' ? 'DEBIT → CREDIT' : 'DETAIL' }}</th>
                <th class="px-3 py-3 font-bold">STATUS / RISK</th>
                <th class="px-3 py-3 font-bold">AGE</th>
                <th class="px-3 py-3 font-bold">ACTION</th>
              </tr>
            </thead>
            <tbody>
              <tr v-if="!rows.length">
                <td class="px-3 py-10 text-center text-muted-foreground" colspan="6">No records found.</td>
              </tr>
              <tr
                v-for="row in rows"
                :key="String(row.id)"
                class="border-b border-border transition hover:bg-muted/40"
                :class="selected?.id === row.id ? 'bg-accent/40' : ''"
              >
                <td class="px-3 py-4">
                  <b class="font-mono text-xs">{{ String(row.id || row.reference || '—').slice(0, 13) }}</b>
                </td>
                <td class="px-3 py-4">
                  <b class="block text-sm">{{ row.name || row.fullName || row.description || row.type || 'Record' }}</b>
                  <small class="text-xs text-muted-foreground">{{ row.country || row.rail || row.actor || row.currency || 'Aurelia Banking' }}</small>
                </td>
                <td class="px-3 py-4 text-sm">
                  <template v-if="route.name === 'ledger'">{{ row.debit }} → {{ row.credit }}</template>
                  <b v-else>
                    {{
                      row.amount != null
                        ? money(Number(row.amount), String(row.currency || 'USD'))
                        : row.detail || row.type || row.actor || '—'
                    }}
                  </b>
                </td>
                <td class="px-3 py-4">
                  <Badge :variant="badgeVariant(row)">{{ row.status || row.risk || 'ACTIVE' }}</Badge>
                </td>
                <td class="px-3 py-4 text-sm text-muted-foreground">{{ row.age || '—' }}</td>
                <td class="px-3 py-4">
                  <div class="flex flex-wrap items-center gap-2">
                    <template v-if="route.name === 'loans'">
                      <Button v-if="Number(row.statusCode) === 0" size="sm" @click="act(row, 'approve')">Approve</Button>
                      <Button v-else-if="Number(row.statusCode) === 1" size="sm" @click="act(row, 'disburse')">Disburse</Button>
                      <Button v-else variant="secondary" size="sm" @click="openRow(row)">Open</Button>
                      <Button v-if="Number(row.statusCode) === 0" variant="secondary" size="sm" @click="act(row, 'reject')">Reject</Button>
                    </template>
                    <template v-else-if="route.name === 'fraud'">
                      <Button size="sm" @click="openRow(row)">Review</Button>
                      <Button variant="secondary" size="sm" @click="act(row, 'assess')">Re-assess</Button>
                    </template>
                    <template v-else-if="route.name === 'payments'">
                      <Button v-if="Number(row.statusCode) < 4" size="sm" @click="act(row, 'advance')">Advance</Button>
                      <Button v-else variant="secondary" size="sm" @click="openRow(row)">Open</Button>
                    </template>
                    <template v-else-if="route.name === 'customers'">
                      <Button v-if="Number(row.statusCode) === 0" size="sm" @click="act(row, 'verify')">Verify KYC</Button>
                      <Button v-else variant="secondary" size="sm" @click="openRow(row)">Open</Button>
                      <Button v-if="Number(row.statusCode) === 0" variant="secondary" size="sm" @click="act(row, 'reject')">Reject</Button>
                    </template>
                    <template v-else>
                      <Button size="sm" @click="openRow(row)">Open</Button>
                    </template>
                    <Button variant="ghost" size="icon" @click="openRow(row)"><MoreHorizontal :size="17" /></Button>
                  </div>
                </td>
              </tr>
            </tbody>
          </Table>
        </div>

        <div v-if="selected" class="mt-4 flex flex-col gap-3 rounded-xl border border-border bg-muted/50 px-4 py-3 text-sm sm:flex-row sm:items-center sm:justify-between">
          <div>
            <b>Selected:</b> {{ selected.id }}
            · {{ selected.name || selected.fullName || selected.reference || selected.action || 'Record' }}
            · {{ selected.status || selected.risk || '' }}
          </div>
          <Button variant="secondary" size="sm" @click="selected = null">Close</Button>
        </div>

        <div class="mt-5 flex flex-col gap-3 text-sm text-muted-foreground sm:flex-row sm:items-center sm:justify-between">
          <span>Showing {{ rows.length }} of {{ filtered.length }} records</span>
          <div class="flex gap-1">
            <Button variant="outline" size="icon" class="h-8 w-8" :disabled="page <= 1" @click="page = Math.max(1, page - 1)">‹</Button>
            <Button
              v-for="p in totalPages"
              :key="p"
              :variant="page === p ? 'default' : 'outline'"
              size="icon"
              class="h-8 w-8"
              @click="page = p"
            >
              {{ p }}
            </Button>
            <Button variant="outline" size="icon" class="h-8 w-8" :disabled="page >= totalPages" @click="page = Math.min(totalPages, page + 1)">›</Button>
          </div>
        </div>
      </Card>
    </template>
  </AppLayout>
</template>
