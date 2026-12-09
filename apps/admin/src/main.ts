import { createApp } from 'vue'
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

const saved = localStorage.getItem('admin_locale')
const browser = navigator.language?.toLowerCase().startsWith('tr') ? 'tr' : 'en'

const i18n = createI18n({
  legacy: false,
  locale: saved || browser,
  fallbackLocale: 'en',
  messages: { en, tr },
})

await loadRuntimeConfig()

createApp(App).use(router).use(i18n).use(PrimeVue, { theme: { preset: Aura } }).mount('#app')
