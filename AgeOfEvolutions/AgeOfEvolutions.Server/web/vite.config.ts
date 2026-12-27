import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// „npm run dev“ zeigt die Oberfläche mit sofortigen Änderungen und holt die Daten vom laufenden Server
export default defineConfig({
  plugins: [react(), tailwindcss()],
  // Nichts in den HTML-Text einbetten: Die Seite erlaubt nur eigene Dateien (Content-Security-Policy)
  build: { outDir: '../wwwroot', emptyOutDir: true, assetsInlineLimit: 0, modulePreload: { polyfill: false } },
  server: { proxy: { '/api': process.env.SERVER ?? 'http://localhost:8090' } },
})
