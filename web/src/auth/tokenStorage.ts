const TOKEN_KEY = 'rap.token'
const EXPIRES_KEY = 'rap.expiresAt'

export const tokenStorage = {
  get(): string | null {
    const token = localStorage.getItem(TOKEN_KEY)
    const expiresAt = localStorage.getItem(EXPIRES_KEY)
    if (!token || !expiresAt) return null
    if (new Date(expiresAt).getTime() <= Date.now()) {
      this.clear()
      return null
    }
    return token
  },

  set(token: string, expiresAt: string) {
    localStorage.setItem(TOKEN_KEY, token)
    localStorage.setItem(EXPIRES_KEY, expiresAt)
  },

  clear() {
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(EXPIRES_KEY)
  },
}
