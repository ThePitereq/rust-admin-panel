import { useEffect, useRef, useState } from 'react'
import { useAuth } from '../auth/useAuth'
import { Modal } from './Modal'

export function SteamReturn() {
  const { loginWithSteamCode } = useAuth()
  const [failed, setFailed] = useState(false)
  const started = useRef(false)

  useEffect(() => {
    if (started.current) return
    started.current = true
    const params = new URLSearchParams(window.location.search)
    const code = params.get('code')
    const error = params.get('error')
    if (!code && !error) return
    window.history.replaceState(null, '', '/')
    const signIn = code ? loginWithSteamCode(code) : Promise.reject(new Error(error ?? ''))
    signIn.catch(() => setFailed(true))
  }, [loginWithSteamCode])

  if (!failed) return null
  return (
    <Modal title="Login" onClose={() => setFailed(false)} fullScreen>
      <p>Steam login was cancelled, failed or the link expired.</p>
    </Modal>
  )
}
