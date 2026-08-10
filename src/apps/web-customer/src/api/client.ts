import axios from 'axios'

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || 'http://localhost:5080',
})

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('customer_token')
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error) => {
    const url = String(error?.config?.url || '')
    if (error?.response?.status === 401 && !url.includes('/identity/login')) {
      localStorage.removeItem('customer_token')
      localStorage.removeItem('customer_id')
      if (!location.pathname.includes('/login')) location.assign('/login')
    }
    return Promise.reject(error)
  },
)
