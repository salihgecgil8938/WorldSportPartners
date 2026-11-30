<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { logout } from './api/client'

const { t, locale } = useI18n()
const router = useRouter()
const token = () => !!localStorage.getItem('admin_access_token')

function setLang(lang: string) {
  locale.value = lang
  localStorage.setItem('admin_locale', lang)
}

function doLogout() {
  logout()
  router.push('/login')
}
</script>

<template>
  <div class="shell">
    <header v-if="token()">
      <strong>{{ t('brand') }}</strong>
      <nav>
        <router-link to="/sports">{{ t('nav.sports') }}</router-link>
        <router-link to="/locations">{{ t('nav.locations') }}</router-link>
        <router-link to="/users">{{ t('nav.users') }}</router-link>
        <button type="button" @click="doLogout">{{ t('nav.logout') }}</button>
        <button type="button" :class="{ on: locale === 'tr' }" @click="setLang('tr')">TR</button>
        <button type="button" :class="{ on: locale === 'en' }" @click="setLang('en')">EN</button>
      </nav>
    </header>
    <main>
      <router-view />
    </main>
  </div>
</template>

<style scoped>
.shell { min-height: 100vh; background: linear-gradient(180deg, #1e293b, #0f172a); color: #e2e8f0; }
header { display: flex; justify-content: space-between; gap: 1rem; padding: 1rem 1.25rem; border-bottom: 1px solid #334155; flex-wrap: wrap; }
nav { display: flex; gap: .75rem; align-items: center; flex-wrap: wrap; }
nav a { color: #94a3b8; text-decoration: none; }
nav a.router-link-active { color: #fff; }
button { background: transparent; border: 1px solid #475569; color: #cbd5e1; border-radius: 6px; padding: .25rem .5rem; cursor: pointer; }
button.on { background: #0369a1; border-color: #0369a1; color: #fff; }
main { padding: 1.25rem; max-width: 1000px; margin: 0 auto; }
</style>
