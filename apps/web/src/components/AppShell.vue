<script setup lang="ts">
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import NotificationBell from './NotificationBell.vue'

const { t, locale } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const fullBleed = computed(() => ['home', 'login', 'register', 'forgot', 'reset'].includes(String(route.name)))

function setLang(lang: string) {
  locale.value = lang
  localStorage.setItem('locale', lang)
}

watch(
  locale,
  () => {
    document.title = t('brand')
  },
  { immediate: true },
)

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
        <span class="mark" aria-hidden="true">TT</span>
        <span class="name">{{ t('brand') }}</span>
      </router-link>
      <nav>
        <router-link to="/">{{ t('nav.home') }}</router-link>
        <template v-if="auth.isAuthenticated">
          <router-link to="/search">{{ t('nav.search') }}</router-link>
          <router-link to="/coaches">{{ t('nav.coaches') }}</router-link>
          <router-link to="/requests">{{ t('nav.requests') }}</router-link>
          <router-link to="/sessions">{{ t('nav.sessions') }}</router-link>
          <router-link to="/messages">{{ t('nav.messages') }}</router-link>
          <router-link to="/profile">{{ t('nav.profile') }}</router-link>
          <NotificationBell />
          <button type="button" class="linkish" @click="logout">{{ t('nav.logout') }}</button>
        </template>
        <template v-else>
          <router-link to="/login">{{ t('nav.login') }}</router-link>
          <router-link class="cta" to="/register">{{ t('nav.register') }}</router-link>
        </template>
        <span class="langs" role="group" :aria-label="t('nav.home')">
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
    radial-gradient(circle at 14% 16%, rgba(168,216,208,.22), transparent 32%),
    radial-gradient(circle at 90% 10%, rgba(186,210,230,.2), transparent 30%);
  z-index: 0;
}
.top, .main { position: relative; z-index: 1; }
.top {
  position: sticky;
  top: 0;
  z-index: 20;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding: 0.85rem clamp(1rem, 3vw, 1.5rem);
  border-bottom: 1px solid rgba(95,158,148,.12);
  background: linear-gradient(180deg, rgba(255,252,250,.88), rgba(255,255,255,.62));
  backdrop-filter: blur(16px) saturate(1.2);
}
.brand {
  display: flex;
  align-items: center;
  gap: .7rem;
  text-decoration: none;
  color: var(--wsp-ink);
  flex-shrink: 0;
}
.mark {
  width: 2.2rem; height: 2.2rem; border-radius: 11px;
  display: grid; place-items: center;
  font-size: .7rem; font-weight: 800; letter-spacing: .05em;
  background: linear-gradient(150deg, #b6e0d7, #5f9e94);
  color: #16352f;
  box-shadow: inset 0 1px 0 rgba(255,255,255,.45);
}
.name {
  font-family: var(--font-display);
  font-size: clamp(0.95rem, 2.2vw, 1.2rem);
  font-weight: 700;
  letter-spacing: -.02em;
  line-height: 1.15;
  max-width: 14rem;
}
nav {
  display: flex;
  flex-wrap: wrap;
  gap: .15rem .2rem;
  align-items: center;
  font-size: .93rem;
}
nav a, .linkish {
  color: var(--wsp-muted);
  text-decoration: none;
  background: none;
  border: 0;
  cursor: pointer;
  font: inherit;
  font-weight: 500;
  padding: .42rem .7rem;
  border-radius: 10px;
  transition: color .15s ease, background .15s ease;
}
nav a:hover, .linkish:hover {
  color: var(--wsp-ink);
  background: rgba(255,255,255,.55);
}
nav a.router-link-active {
  color: var(--wsp-accent-ink);
  background: rgba(215,239,232,.7);
}
.cta {
  background: linear-gradient(160deg, #78b3a8, #54968c) !important;
  color: #fff !important;
  padding: .45rem .95rem !important;
  border-radius: 12px !important;
  font-weight: 600;
  box-shadow: 0 8px 18px rgba(84,150,140,.22);
}
.cta:hover { filter: brightness(1.04); }
.langs {
  display: inline-flex;
  gap: .28rem;
  margin-left: .35rem;
  padding-left: .55rem;
  border-left: 1px solid rgba(106,119,136,.16);
}
.langs button {
  background: transparent;
  border: 1px solid transparent;
  color: var(--wsp-muted);
  padding: .28rem .48rem;
  border-radius: 8px;
  cursor: pointer;
  font-weight: 650;
  font-size: .82rem;
}
.langs button.on {
  background: #fff;
  color: var(--wsp-accent-ink);
  border-color: rgba(95,158,148,.22);
  box-shadow: var(--wsp-shadow-sm);
}
.main {
  padding: var(--space-page);
  max-width: 1080px;
  margin: 0 auto;
}
.main.bleed {
  padding: 0;
  max-width: none;
  margin: 0;
}
@media (max-width: 900px) {
  .top {
    flex-direction: column;
    align-items: stretch;
    gap: .7rem;
  }
  nav {
    gap: .2rem;
    font-size: .88rem;
    overflow-x: auto;
    flex-wrap: nowrap;
    padding-bottom: .15rem;
    -webkit-overflow-scrolling: touch;
  }
  nav a, .linkish { white-space: nowrap; }
  .name { font-size: 1.12rem; }
  .langs { border-left: 0; padding-left: 0; margin-left: auto; }
}
@media (max-width: 520px) {
  .main { padding: 1rem; }
}
</style>
