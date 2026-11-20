import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The API's CORS policy allows exactly http://localhost:5173 (contracts/health-api.openapi.yaml),
// so the dev server must fail rather than silently move to another port.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    strictPort: true,
  },
})
