import { useEffect, useState } from 'react'

const DEFAULT_TITLE = 'Rust Server Map'
const TEMPLATE_LOGO = '/logo_template.png'
const CUSTOM_LOGO = '/logo.png'

/** Title from config.json and the logo: logo.png when the owner added one, the template otherwise. */
export function useSiteBranding() {
  const [title, setTitle] = useState(DEFAULT_TITLE)
  const [logo, setLogo] = useState(TEMPLATE_LOGO)

  useEffect(() => {
    fetch('/config.json')
      .then((response) => response.json())
      .then((config: { title?: unknown }) => {
        if (typeof config.title === 'string' && config.title.trim()) setTitle(config.title.trim())
      })
      .catch(() => {}) // missing or broken file: keep the default

    // A missing file is answered with index.html, which fails to load as an image.
    const probe = new Image()
    probe.onload = () => setLogo(CUSTOM_LOGO)
    probe.src = CUSTOM_LOGO
  }, [])

  useEffect(() => {
    document.title = title
    document.querySelector<HTMLLinkElement>('link[rel="icon"]')?.setAttribute('href', logo)
  }, [title, logo])

  return { title, logo }
}
