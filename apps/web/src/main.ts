import { createApp } from 'vue'
import { createPinia } from 'pinia'
import { createI18n } from 'vue-i18n'
import PrimeVue from 'primevue/config'
import Aura from '@primevue/themes/aura'
import 'primeicons/primeicons.css'
import './styles/theme.css'
import App from './App.vue'
import router from './router'
import { loadRuntimeConfig } from './config'
import en from './i18n/en.json'
import tr from './i18n/tr.json'

const saved = localStorage.getItem('locale')
const browser = navigator.language?.toLowerCase().startsWith('tr') ? 'tr' : 'en'

const i18n = createI18n({
  legacy: false,
  locale: saved || browser,
  fallbackLocale: 'en',
  messages: { en, tr },
})

await loadRuntimeConfig()

const app = createApp(App)
app.use(createPinia())
app.use(router)
app.use(i18n)
app.use(PrimeVue, { theme: { preset: Aura } })
app.mount('#app')
