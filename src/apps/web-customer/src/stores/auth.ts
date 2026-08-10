import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { api } from '@/api/client'
import {
  decodeJwt,
  displayNameFromClaims,
  initialsFromName,
  rolesFromClaims,
  subjectFromClaims,
} from '@/lib/jwt'

type CustomerRow = { id: string; userId?: string; fullName?: string }

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('customer_token') || '')
  const customerId = ref(localStorage.getItem('customer_id') || '')
  const loading = ref(false)
  const error = ref('')
  const profileReady = ref(Boolean(customerId.value))

  const claims = computed(() => (token.value ? decodeJwt(token.value) : null))
  const userId = computed(() => subjectFromClaims(claims.value))
  const email = computed(() => String(claims.value?.email || claims.value?.name || ''))
  const displayName = computed(() => displayNameFromClaims(claims.value))
  const initials = computed(() => initialsFromName(displayName.value))
  const roles = computed(() => rolesFromClaims(claims.value))
  const roleLabel = computed(() => roles.value[0] || 'Premier client')

  async function ensureCustomerProfile() {
    if (!token.value) throw new Error('Not signed in')
    if (!userId.value) throw new Error('Missing user id in token')

    const { data } = await api.get<CustomerRow[]>('/customers', {
      params: { userId: userId.value },
    })
    const list = Array.isArray(data) ? data : []
    if (list.length) {
      customerId.value = String(list[0].id)
      localStorage.setItem('customer_id', customerId.value)
      profileReady.value = true
      return customerId.value
    }

    const { data: created } = await api.post<CustomerRow>('/customers', {
      userId: userId.value,
      fullName: displayName.value,
      nationalId: `NID-${userId.value.replace(/-/g, '').slice(0, 10)}`,
    })
    customerId.value = String(created.id)
    localStorage.setItem('customer_id', customerId.value)
    profileReady.value = true
    return customerId.value
  }

  async function login(emailValue: string, password: string) {
    loading.value = true
    error.value = ''
    try {
      const { data } = await api.post<{ accessToken: string }>('/identity/login', {
        email: emailValue,
        password,
      })
      token.value = data.accessToken
      localStorage.setItem('customer_token', token.value)
      await ensureCustomerProfile()
    } catch {
      token.value = ''
      customerId.value = ''
      localStorage.removeItem('customer_token')
      localStorage.removeItem('customer_id')
      error.value = 'We could not sign you in. Check your details and try again.'
      throw new Error(error.value)
    } finally {
      loading.value = false
    }
  }

  function logout() {
    token.value = ''
    customerId.value = ''
    profileReady.value = false
    localStorage.removeItem('customer_token')
    localStorage.removeItem('customer_id')
  }

  return {
    token,
    customerId,
    loading,
    error,
    profileReady,
    claims,
    userId,
    email,
    displayName,
    initials,
    roles,
    roleLabel,
    login,
    logout,
    ensureCustomerProfile,
  }
})
