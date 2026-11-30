<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const { t, locale } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const fullBleed = computed(() => ['home', 'login', 'register'].includes(String(route.name)))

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
          <router-link to="/sessions">{{ t('nav.sessions') }}</router-link>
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
    <main class="main" :class="{ bleed: fullBleed }">
      <slot />
    </main>
  </div>
</template>

<style scoped>
.shell { position: relative; min-height: 100vh; overflow-x: clip; }
.ambient {
  pointer-events: none;
  position: fixed; inset: 0;
  background:
    radial-gradient(circle at 12% 18%, rgba(168,216,208,.28), transparent 30%),
    radial-gradient(circle at 88% 12%, rgba(186,210,230,.25), transparent 28%);
  z-index: 0;
}
.top, .main { position: relative; z-index: 1; }
.top {
  display: flex; justify-content: space-between; align-items: center; gap: 1rem;
  padding: 1rem 1.5rem;
  border-bottom: 1px solid rgba(95,158,148,.12);
  background: linear-gradient(180deg, rgba(255,255,255,.72), rgba(255,255,255,.42));
  backdrop-filter: blur(14px);
}
.brand { display: flex; align-items: center; gap: .65rem; text-decoration: none; color: var(--wsp-ink); }
.mark {
  width: 2.15rem; height: 2.15rem; border-radius: 12px;
  display: grid; place-items: center;
  font-size: .72rem; font-weight: 800; letter-spacing: .04em;
  background: linear-gradient(145deg, #a8d8d0, #5f9e94);
  color: #1f3d38;
}
.name { font-family: var(--font-display); font-size: 1.3rem; font-weight: 700; letter-spacing: -.02em; }
nav { display: flex; flex-wrap: wrap; gap: .75rem; align-items: center; font-size: .95rem; }
nav a, .linkish {
  color: var(--wsp-muted); text-decoration: none; background: none; border: 0;
  cursor: pointer; font: inherit; font-weight: 500;
}
nav a.router-link-active { color: var(--wsp-ink); }
.cta {
  background: linear-gradient(135deg, #7fb8ae, #5f9e94);
  color: #fff !important; padding: .4rem .9rem; border-radius: 999px; font-weight: 600;
  box-shadow: 0 8px 20px rgba(95,158,148,.22);
}
.langs button {
  background: transparent; border: 1px solid rgba(106,119,136,.22); color: var(--wsp-muted);
  padding: .22rem .48rem; border-radius: 8px; cursor: pointer; font-weight: 600;
}
.langs button.on {
  background: var(--wsp-accent-soft);
  color: var(--wsp-accent-ink);
  border-color: transparent;
}
.main {
  padding: 1.5rem;
  max-width: 1040px;
  margin: 0 auto;
}
.main.bleed {
  padding: 0;
  max-width: none;
  margin: 0;
}
@media (max-width: 860px) {
  .top {
    flex-direction: column;
    align-items: stretch;
    gap: .85rem;
  }
  nav {
    gap: .55rem .7rem;
    font-size: .9rem;
  }
  .name { font-size: 1.15rem; }
}
@media (max-width: 520px) {
  .main { padding: 1rem; }
}
</style>
