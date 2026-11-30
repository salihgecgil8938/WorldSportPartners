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
    <div class="ambient" aria-hidden="true" />
    <header class="top">
      <router-link class="brand" to="/">
        <span class="mark">WSP</span>
        <span class="name">{{ t('brand') }}</span>
      </router-link>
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
.shell { position: relative; min-height: 100vh; }
.ambient {
  pointer-events: none;
  position: fixed; inset: 0;
  background:
    radial-gradient(circle at 15% 20%, rgba(45,212,191,.12), transparent 28%),
    radial-gradient(circle at 85% 15%, rgba(20,184,166,.1), transparent 26%);
  z-index: 0;
}
.top, .main { position: relative; z-index: 1; }
.top {
  display: flex; justify-content: space-between; align-items: center; gap: 1rem;
  padding: 1rem 1.5rem;
  border-bottom: 1px solid rgba(255,255,255,.07);
  background: linear-gradient(180deg, rgba(4,24,22,.75), rgba(4,24,22,.35));
  backdrop-filter: blur(12px);
}
.brand { display: flex; align-items: center; gap: .65rem; text-decoration: none; color: #f0fdf9; }
.mark {
  width: 2.1rem; height: 2.1rem; border-radius: 10px;
  display: grid; place-items: center;
  font-size: .72rem; font-weight: 800; letter-spacing: .04em;
  background: linear-gradient(145deg, #5eead4, #0f766e);
  color: #042f2e;
}
.name { font-family: var(--font-display); font-size: 1.35rem; font-weight: 700; letter-spacing: -.02em; }
nav { display: flex; flex-wrap: wrap; gap: .75rem; align-items: center; font-size: .95rem; }
nav a, .linkish {
  color: var(--wsp-muted); text-decoration: none; background: none; border: 0;
  cursor: pointer; font: inherit;
}
nav a.router-link-active { color: #fff; }
.cta {
  background: linear-gradient(135deg, #2dd4bf, #0f766e);
  color: #042f2e !important; padding: .35rem .8rem; border-radius: 999px; font-weight: 700;
}
.langs button {
  background: transparent; border: 1px solid rgba(255,255,255,.18); color: var(--wsp-muted);
  padding: .2rem .45rem; border-radius: 6px; cursor: pointer;
}
.langs button.on { background: rgba(15,118,110,.55); color: #fff; border-color: transparent; }
.main { padding: 1.5rem; max-width: 1040px; margin: 0 auto; }
@media (max-width: 720px) {
  .top { flex-direction: column; align-items: flex-start; }
}
</style>
