<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { logout } from './api/client'

const { t, locale } = useI18n()
const router = useRouter()
const route = useRoute()
const authed = computed(() => !!localStorage.getItem('admin_access_token') && route.path !== '/login')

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
    <header v-if="authed" class="top">
      <div class="brand">
        <span class="mark">ADM</span>
        <strong>{{ t('brand') }}</strong>
      </div>
      <nav>
        <router-link to="/sports">{{ t('nav.sports') }}</router-link>
        <router-link to="/locations">{{ t('nav.locations') }}</router-link>
        <router-link to="/users">{{ t('nav.users') }}</router-link>
        <button type="button" class="ghost" @click="doLogout">{{ t('nav.logout') }}</button>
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
.shell { min-height: 100vh; }
.top {
  display: flex; justify-content: space-between; gap: 1rem; flex-wrap: wrap;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid rgba(148,163,184,.15);
  background: rgba(2, 6, 23, .55);
  backdrop-filter: blur(10px);
}
.brand { display: flex; align-items: center; gap: .65rem; }
.mark {
  width: 2rem; height: 2rem; border-radius: 8px; display: grid; place-items: center;
  font-size: .7rem; font-weight: 800; background: linear-gradient(135deg, #7dd3fc, #0284c7); color: #082f49;
}
nav { display: flex; gap: .75rem; align-items: center; flex-wrap: wrap; }
nav a { color: #94a3b8; text-decoration: none; }
nav a.router-link-active { color: #fff; }
button {
  background: transparent; border: 1px solid #475569; color: #cbd5e1;
  border-radius: 8px; padding: .25rem .55rem; cursor: pointer;
}
button.on { background: #0369a1; border-color: #0369a1; color: #fff; }
button.ghost { border-color: #64748b; }
main { padding: 1.25rem; max-width: 1040px; margin: 0 auto; }
</style>
