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
  border-bottom: 1px solid rgba(106,158,184,.16);
  background: rgba(255, 255, 255, .7);
  backdrop-filter: blur(12px);
}
.brand { display: flex; align-items: center; gap: .65rem; }
.mark {
  width: 2rem; height: 2rem; border-radius: 10px; display: grid; place-items: center;
  font-size: .7rem; font-weight: 800;
  background: linear-gradient(135deg, #b7d4e4, #6a9eb8); color: #1e3a4a;
}
nav { display: flex; gap: .75rem; align-items: center; flex-wrap: wrap; }
nav a { color: var(--adm-muted); text-decoration: none; font-weight: 500; }
nav a.router-link-active { color: var(--adm-ink); }
button {
  background: transparent; border: 1px solid rgba(106,119,136,.25); color: var(--adm-muted);
  border-radius: 8px; padding: .25rem .55rem; cursor: pointer; font-weight: 600;
}
button.on { background: #d7ebf3; border-color: transparent; color: #1e3a4a; }
button.ghost { border-color: rgba(106,119,136,.25); }
main { padding: 1.25rem; max-width: 1040px; margin: 0 auto; }
</style>
