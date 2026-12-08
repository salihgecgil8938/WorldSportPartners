import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vite'

// Proxy straight to API / Identity so local login works without the YARP gateway.
// Gateway (:5000) remains optional for full-stack demos.
export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: 'http://localhost:5100', changeOrigin: true },
      '/account': { target: 'http://localhost:5200', changeOrigin: true },
      '/connect': { target: 'http://localhost:5200', changeOrigin: true },
      '/.well-known': { target: 'http://localhost:5200', changeOrigin: true },
    },
  },
})
