const TOKEN_KEY = 'rap.token'
const EXPIRES_KEY = 'rap.expiresAt'
const ROLE_KEY = 'rap.role'

export const tokenStorage = {
  has(): boolean {
    return localStorage.getItem(TOKEN_KEY) !== null
  },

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

  set(token: string, expiresAt: string, role: string) {
    localStorage.setItem(TOKEN_KEY, token)
    localStorage.setItem(EXPIRES_KEY, expiresAt)
    localStorage.setItem(ROLE_KEY, role)
  },

  getRole(): string | null {
    return this.get() ? localStorage.getItem(ROLE_KEY) : null
  },

  clear() {
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(EXPIRES_KEY)
    localStorage.removeItem(ROLE_KEY)
  },
}
