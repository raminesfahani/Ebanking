import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { api } from '@/api/client'
import { decodeJwt, displayNameFromClaims, initialsFromName, rolesFromClaims } from '@/lib/jwt'

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('admin_token') || '')
  const loading = ref(false)
  const error = ref('')
  const claims = computed(() => (token.value ? decodeJwt(token.value) : null))
  const email = computed(() => String(claims.value?.email || claims.value?.name || ''))
  const displayName = computed(() => displayNameFromClaims(claims.value))
  const initials = computed(() => initialsFromName(displayName.value))
  const roles = computed(() => rolesFromClaims(claims.value))
  const roleLabel = computed(() => roles.value[0] || 'Operations')

  async function login(emailValue: string, password: string) {
    loading.value = true
    error.value = ''
    try {
      const { data } = await api.post<{ accessToken: string }>('/identity/login', {
        email: emailValue,
        password,
      })
      token.value = data.accessToken
      localStorage.setItem('admin_token', token.value)
    } catch {
      error.value = 'Access denied. Verify your staff credentials.'
      throw new Error(error.value)
    } finally {
      loading.value = false
    }
  }

  function logout() {
    token.value = ''
    localStorage.removeItem('admin_token')
  }

  return { token, loading, error, email, displayName, initials, roles, roleLabel, login, logout }
})
