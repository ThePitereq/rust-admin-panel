import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

// Dev: przeglądarka woła /api/... na porcie Vite, a Vite przekazuje to do naszego API.
// Dzięki temu nie potrzeba CORS. Na produkcji robi to samo Nginx (jedna domena, /api -> API).
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5115',
        changeOrigin: true,
      },
    },
  },
})