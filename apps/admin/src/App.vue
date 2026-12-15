<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { logout } from './api/client'

const { t, locale } = useI18n()
const router = useRouter()
const route = useRoute()
const token = ref(localStorage.getItem('admin_access_token'))
const authed = computed(() => !!token.value && route.path !== '/login')

watch(
  () => route.fullPath,
  () => {
    token.value = localStorage.getItem('admin_access_token')
  },
)

function setLang(lang: string) {
  locale.value = lang
  localStorage.setItem('admin_locale', lang)
}

watch(
  locale,
  () => {
    document.title = t('brand')
  },
  { immediate: true },
)

function doLogout() {
  logout()
  token.value = null
  router.push('/login')
}
</script>

<template>
  <div class="shell">
    <header v-if="authed" class="top">
      <div class="brand">
        <img class="mark" src="/favicon.svg" width="36" height="36" alt="" aria-hidden="true" />
        <div>
          <strong>{{ t('brand') }}</strong>
          <span class="sub">Admin</span>
        </div>
      </div>
      <nav>
        <router-link to="/sports">{{ t('nav.sports') }}</router-link>
        <router-link to="/locations">{{ t('nav.locations') }}</router-link>
        <router-link to="/users">{{ t('nav.users') }}</router-link>
        <router-link to="/contact">{{ t('nav.contact') }}</router-link>
        <router-link to="/messages">{{ t('nav.messages') }}</router-link>
        <router-link to="/notifications">{{ t('nav.notifications') }}</router-link>
        <button type="button" class="ghost" @click="doLogout">{{ t('nav.logout') }}</button>
        <span class="langs">
          <button type="button" :class="{ on: locale === 'tr' }" @click="setLang('tr')">TR</button>
          <button type="button" :class="{ on: locale === 'en' }" @click="setLang('en')">EN</button>
        </span>
      </nav>
    </header>
    <main :class="{ login: !authed }">
      <router-view />
    </main>
  </div>
</template>

<style scoped>
.shell { min-height: 100vh; position: relative; z-index: 1; }
.top {
  position: sticky;
  top: 0;
  z-index: 10;
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
  padding: .9rem clamp(1rem, 3vw, 1.35rem);
  border-bottom: 1px solid rgba(106,158,184,.14);
  background: rgba(255, 252, 250, .82);
  backdrop-filter: blur(14px);
}
.brand { display: flex; align-items: center; gap: .7rem; }
.brand strong {
  display: block;
  font-family: var(--font-display);
  font-size: 1.15rem;
  letter-spacing: -.02em;
}
.sub {
  display: block;
  color: var(--adm-muted);
  font-size: .78rem;
  font-weight: 600;
  letter-spacing: .04em;
  text-transform: uppercase;
}
.mark {
  width: 2.25rem;
  height: 2.25rem;
  border-radius: 11px;
  display: block;
  flex-shrink: 0;
  box-shadow: 0 1px 2px rgba(30, 58, 74, .12);
}
nav { display: flex; gap: .25rem; align-items: center; flex-wrap: wrap; }
nav a {
  color: var(--adm-muted);
  text-decoration: none;
  font-weight: 500;
  padding: .4rem .7rem;
  border-radius: 10px;
}
nav a.router-link-active {
  color: #1e3a4a;
  background: rgba(215,235,243,.8);
}
nav a:hover { color: var(--adm-ink); }
button {
  background: transparent;
  border: 1px solid transparent;
  color: var(--adm-muted);
  border-radius: 8px;
  padding: .28rem .55rem;
  cursor: pointer;
  font-weight: 600;
  font: inherit;
}
button.on {
  background: #fff;
  border-color: rgba(106,158,184,.25);
  color: #1e3a4a;
}
button.ghost {
  border-color: rgba(106,119,136,.2);
  margin-left: .25rem;
}
.langs {
  display: inline-flex;
  gap: .2rem;
  margin-left: .35rem;
  padding-left: .55rem;
  border-left: 1px solid rgba(106,119,136,.16);
}
main {
  padding: clamp(1.15rem, 3vw, 1.5rem);
  max-width: 1080px;
  margin: 0 auto;
}
main.login {
  max-width: none;
  padding: 0;
  min-height: 100vh;
}
</style>
