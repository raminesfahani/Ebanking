import { defineStore } from 'pinia'
import { ref } from 'vue'
import { api } from '@/api/client'
export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('admin_token') || ''); const loading = ref(false); const error = ref('')
  async function login(email: string, password: string) {
    loading.value = true; error.value = ''
    try { const { data } = await api.post<{ accessToken: string }>('/identity/login', { email, password }); token.value = data.accessToken; localStorage.setItem('admin_token', token.value) }
    catch { error.value = 'Access denied. Verify your staff credentials.'; throw new Error(error.value) } finally { loading.value = false }
  }
  function logout() { token.value = ''; localStorage.removeItem('admin_token') }
  return { token, loading, error, login, logout }
})
