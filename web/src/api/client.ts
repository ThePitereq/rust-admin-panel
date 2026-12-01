import axios from 'axios'
import { tokenStorage } from '../auth/tokenStorage'

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? '',
})

api.interceptors.request.use((config) => {
  const token = tokenStorage.get()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (
      axios.isAxiosError(error) &&
      error.response?.status === 401 &&
      !error.config?.url?.includes('/api/auth/login')
    ) {
      tokenStorage.clear()
      window.location.assign('/login')
    }
    return Promise.reject(error)
  },
)
