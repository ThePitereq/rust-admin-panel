import { Navigate, Route, Routes } from 'react-router-dom'
import { RequireAuth } from './auth/RequireAuth'
import { Layout } from './components/Layout'
import { DashboardPage } from './pages/DashboardPage'
import { LoginPage } from './pages/LoginPage'
import { PlayerPage } from './pages/PlayerPage'
import { PlayersPage } from './pages/PlayersPage'
import {SteamCallbackPage} from './pages/SteamCallbackPage.tsx';
import { ComingSoonPage, SiteLayout } from './components/SiteLayout'
import { LiveMapPage } from './pages/LiveMapPage'

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/auth/callback" element={<SteamCallbackPage />} />
      <Route element={<SiteLayout />}>
        <Route path="map" element={<LiveMapPage />} />
        <Route path="stats" element={<ComingSoonPage title="Statistics" />} />
        <Route path="vote" element={<ComingSoonPage title="Map Vote" />} />
        <Route path="account" element={<ComingSoonPage title="Account" />} />
      </Route>
      <Route element={<RequireAuth />}>
        <Route element={<Layout />}>
          <Route index element={<DashboardPage />} />
          <Route path="players" element={<PlayersPage />} />
          <Route path="players/:id" element={<PlayerPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/map" replace />} />
    </Routes>
  )
}
