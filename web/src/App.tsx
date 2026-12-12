import { SiteLayout } from './components/SiteLayout'
import { SteamReturn } from './components/SteamReturn'
import { LiveMapPage } from './pages/LiveMapPage'

export default function App() {
  return (
    <>
      <SiteLayout>
        <LiveMapPage />
      </SiteLayout>
      <SteamReturn />
    </>
  )
}
