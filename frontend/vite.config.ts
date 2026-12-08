/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    // Send API calls to the .NET backend so the login cookie works on one origin.
    proxy: {
      '/api': 'http://localhost:5088',
    },
  },
  build: {
    // The API serves the built app from wwwroot in production.
    outDir: '../backend/MarketPulse.Api/wwwroot',
    emptyOutDir: true,
    // Recharts is large. One bundle is fine for an app this size.
    chunkSizeWarningLimit: 800,
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
  },
})
