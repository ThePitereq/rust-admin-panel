import axios from 'axios'
import { tokenStorage } from '../auth/tokenStorage'

export const SESSION_EXPIRED_EVENT = 'rap:session-expired'

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? '',
})

function expireSession() {
  tokenStorage.clear()
  window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT))
}

api.interceptors.request.use((config) => {
  const hadToken = tokenStorage.has()
  const token = tokenStorage.get()
  if (hadToken && !token) queueMicrotask(expireSession)
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (axios.isAxiosError(error) && error.response?.status === 401 && !error.config?.url?.includes('/api/auth/')) {
      expireSession()
    }
    return Promise.reject(error)
  },
)
