<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const { t, locale } = useI18n()
const auth = useAuthStore()
const router = useRouter()

function setLang(lang: string) {
  locale.value = lang
  localStorage.setItem('locale', lang)
}

function logout() {
  auth.logout()
  router.push({ name: 'home' })
}
</script>

<template>
  <div class="shell">
    <header class="top">
      <router-link class="brand" to="/">{{ t('brand') }}</router-link>
      <nav>
        <router-link to="/">{{ t('nav.home') }}</router-link>
        <template v-if="auth.isAuthenticated">
          <router-link to="/search">{{ t('nav.search') }}</router-link>
          <router-link to="/requests">{{ t('nav.requests') }}</router-link>
          <router-link to="/messages">{{ t('nav.messages') }}</router-link>
          <router-link to="/profile">{{ t('nav.profile') }}</router-link>
          <button type="button" class="linkish" @click="logout">{{ t('nav.logout') }}</button>
        </template>
        <template v-else>
          <router-link to="/login">{{ t('nav.login') }}</router-link>
          <router-link class="cta" to="/register">{{ t('nav.register') }}</router-link>
        </template>
        <span class="langs">
          <button type="button" :class="{ on: locale === 'tr' }" @click="setLang('tr')">TR</button>
          <button type="button" :class="{ on: locale === 'en' }" @click="setLang('en')">EN</button>
        </span>
      </nav>
    </header>
    <main class="main">
      <slot />
    </main>
  </div>
</template>

<style scoped>
.shell { min-height: 100vh; background: linear-gradient(165deg, #0b3d38 0%, #0c1b1a 55%, #081211 100%); color: #e8f5f2; }
.top { display: flex; justify-content: space-between; align-items: center; gap: 1rem; padding: 1rem 1.5rem; border-bottom: 1px solid rgba(255,255,255,.08); }
.brand { font-family: "Fraunces", "Georgia", serif; font-size: 1.45rem; font-weight: 700; color: #f0fdf9; text-decoration: none; letter-spacing: -.02em; }
nav { display: flex; flex-wrap: wrap; gap: .75rem; align-items: center; font-size: .95rem; }
nav a, .linkish { color: #b7d9d1; text-decoration: none; background: none; border: 0; cursor: pointer; font: inherit; }
nav a.router-link-active { color: #fff; }
.cta { background: #14b8a6; color: #042f2e !important; padding: .35rem .75rem; border-radius: 6px; font-weight: 600; }
.langs button { background: transparent; border: 1px solid rgba(255,255,255,.2); color: #b7d9d1; padding: .2rem .45rem; border-radius: 4px; cursor: pointer; }
.langs button.on { background: #134e4a; color: #fff; }
.main { padding: 1.5rem; max-width: 960px; margin: 0 auto; }
@media (max-width: 720px) {
  .top { flex-direction: column; align-items: flex-start; }
}
</style>
