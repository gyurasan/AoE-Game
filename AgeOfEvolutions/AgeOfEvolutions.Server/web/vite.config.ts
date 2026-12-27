import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// „npm run dev“ zeigt die Oberfläche mit sofortigen Änderungen und holt die Daten vom laufenden Server
// Zwei Seiten aus einem Quelltext: die des Spielservers und, mit „--mode konten“, die des Anmeldedienstes
export default defineConfig(({ mode }) => ({
  plugins: [react(), tailwindcss()],
  // Nichts in den HTML-Text einbetten: Die Seite erlaubt nur eigene Dateien (Content-Security-Policy)
  build: {
    emptyOutDir: true, assetsInlineLimit: 0, modulePreload: { polyfill: false },
    ...(mode === 'konten' ? { outDir: '../wwwroot-konten', copyPublicDir: false, rollupOptions: { input: 'konten.html' } } : { outDir: '../wwwroot' }),
  },
  server: { proxy: { '/api': process.env.SERVER ?? 'http://localhost:8090' } },
}))
