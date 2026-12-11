<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api } from '../api/client'
import { useAuthStore } from '../stores/auth'
import NotificationBell from './NotificationBell.vue'

const { t, locale } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const menuOpen = ref(false)
const menuRoot = ref<HTMLElement | null>(null)
const pendingRequests = ref(0)
const unreadMessages = ref(0)
let badgeTimer: number | undefined

const fullBleed = computed(() => ['home', 'login', 'register', 'forgot', 'reset'].includes(String(route.name)))

const menuHasActivity = computed(() => pendingRequests.value > 0 || unreadMessages.value > 0)

const menuItems = computed(() => [
  { to: '/coaches', label: t('nav.coaches'), badge: 0 },
  { to: '/requests', label: t('nav.requests'), badge: pendingRequests.value },
  { to: '/sessions', label: t('nav.sessions'), badge: 0 },
  { to: '/messages', label: t('nav.messages'), badge: unreadMessages.value },
  { to: '/profile', label: t('nav.profile'), badge: 0 },
])

function formatBadge(n: number) {
  return n > 99 ? '99+' : String(n)
}

async function refreshBadges() {
  if (!auth.isAuthenticated) {
    pendingRequests.value = 0
    unreadMessages.value = 0
    return
  }
  try {
    const data = await api<{ pendingRequests: number; unreadMessages: number }>(
      '/api/profiles/me/nav-badges',
    )
    pendingRequests.value = data.pendingRequests || 0
    unreadMessages.value = data.unreadMessages || 0
  } catch {
    /* keep last known */
  }
}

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

watch(
  () => route.fullPath,
  () => {
    menuOpen.value = false
    if (auth.isAuthenticated) refreshBadges()
  },
)

watch(
  () => auth.isAuthenticated,
  (ok) => {
    if (ok) refreshBadges()
    else {
      pendingRequests.value = 0
      unreadMessages.value = 0
      menuOpen.value = false
    }
  },
)

function logout() {
  menuOpen.value = false
  pendingRequests.value = 0
  unreadMessages.value = 0
  auth.logout()
  router.push({ name: 'home' })
}

function toggleMenu() {
  menuOpen.value = !menuOpen.value
  if (menuOpen.value) refreshBadges()
}

function onDocPointer(ev: PointerEvent) {
  if (!menuOpen.value || !menuRoot.value) return
  if (menuRoot.value.contains(ev.target as Node)) return
  menuOpen.value = false
}

function onKey(ev: KeyboardEvent) {
  if (ev.key === 'Escape') menuOpen.value = false
}

onMounted(() => {
  document.addEventListener('pointerdown', onDocPointer)
  document.addEventListener('keydown', onKey)
  refreshBadges()
  badgeTimer = window.setInterval(refreshBadges, 25000)
})

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', onDocPointer)
  document.removeEventListener('keydown', onKey)
  if (badgeTimer) window.clearInterval(badgeTimer)
})
</script>

<template>
  <div class="shell">
    <div class="ambient" aria-hidden="true" />
    <header class="top">
      <router-link class="brand" to="/">
        <img class="mark" src="/favicon.svg" width="36" height="36" alt="" aria-hidden="true" />
        <span class="name">{{ t('brand') }}</span>
      </router-link>
      <nav aria-label="primary">
        <router-link to="/contact">{{ t('nav.contact') }}</router-link>

        <template v-if="auth.isAuthenticated">
          <router-link class="nav-primary" to="/search">{{ t('nav.search') }}</router-link>
          <NotificationBell />
          <div ref="menuRoot" class="menu">
            <button
              type="button"
              class="menu-btn"
              :aria-expanded="menuOpen"
              aria-haspopup="menu"
              :aria-label="t('nav.menu')"
              @click="toggleMenu"
            >
              <span class="menu-label-wrap">
                <span class="menu-label">{{ t('nav.menu') }}</span>
                <span
                  v-if="menuHasActivity"
                  class="menu-dot"
                  aria-hidden="true"
                />
              </span>
              <span class="chev" :class="{ open: menuOpen }" aria-hidden="true" />
            </button>
            <div v-if="menuOpen" class="menu-panel" role="menu">
              <router-link
                v-for="item in menuItems"
                :key="item.to"
                role="menuitem"
                class="menu-item"
                :to="item.to"
                @click="menuOpen = false"
              >
                <span>{{ item.label }}</span>
                <span v-if="item.badge > 0" class="count-badge">{{ formatBadge(item.badge) }}</span>
              </router-link>
              <button type="button" role="menuitem" class="danger" @click="logout">{{ t('nav.logout') }}</button>
            </div>
          </div>
        </template>

        <template v-else>
          <router-link to="/login">{{ t('nav.login') }}</router-link>
          <router-link class="cta" to="/register">{{ t('nav.register') }}</router-link>
        </template>

        <span class="langs" role="group" :aria-label="t('nav.lang')">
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
    radial-gradient(ellipse 55% 40% at 8% 0%, rgba(95,158,148,.14), transparent 55%),
    radial-gradient(ellipse 45% 35% at 100% 8%, rgba(120,160,180,.12), transparent 50%),
    linear-gradient(180deg, #f5faf8 0%, #eef4f2 48%, #f7f9f8 100%);
  z-index: 0;
}
.top, .main { position: relative; z-index: 1; }
.top {
  position: sticky;
  top: 0;
  z-index: 30;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding: 0.75rem clamp(1rem, 3vw, 1.5rem);
  border-bottom: 1px solid rgba(45, 78, 72, .08);
  background: rgba(247, 251, 250, .78);
  backdrop-filter: blur(18px) saturate(1.15);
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
  width: 2.15rem;
  height: 2.15rem;
  border-radius: 10px;
  display: block;
  flex-shrink: 0;
  box-shadow: 0 1px 2px rgba(22, 53, 47, .12);
}
.name {
  font-family: var(--font-display);
  font-size: clamp(0.95rem, 2.2vw, 1.15rem);
  font-weight: 700;
  letter-spacing: -.02em;
  line-height: 1.15;
  max-width: 14rem;
}
nav {
  display: flex;
  flex-wrap: nowrap;
  gap: .1rem .15rem;
  align-items: center;
  font-size: .93rem;
}
nav a, .menu-btn, .linkish {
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
nav a:hover, .menu-btn:hover {
  color: var(--wsp-ink);
  background: rgba(255,255,255,.55);
}
nav a.router-link-active {
  color: var(--wsp-accent-ink);
  background: rgba(215,239,232,.7);
}
.nav-primary {
  font-weight: 650 !important;
  color: var(--wsp-accent-ink) !important;
}
.cta {
  background: linear-gradient(160deg, #5fa094, #3f7f76) !important;
  color: #fff !important;
  padding: .45rem .95rem !important;
  border-radius: 11px !important;
  font-weight: 600;
  box-shadow: 0 6px 16px rgba(63,127,118,.2);
}
.cta:hover { filter: brightness(1.05); }

.menu { position: relative; }
.menu-btn {
  display: inline-flex;
  align-items: center;
  gap: .4rem;
  color: var(--wsp-ink);
  font-weight: 600;
  position: relative;
}
.menu-label-wrap {
  display: inline-flex;
  align-items: center;
  gap: .35rem;
}
.menu-dot {
  width: .45rem;
  height: .45rem;
  border-radius: 50%;
  background: #c45b5b;
  box-shadow: 0 0 0 2px rgba(255,255,255,.7);
  flex-shrink: 0;
}
.chev {
  width: .45rem;
  height: .45rem;
  border-right: 1.5px solid currentColor;
  border-bottom: 1.5px solid currentColor;
  transform: rotate(45deg) translateY(-1px);
  transition: transform .18s ease;
  opacity: .7;
}
.chev.open { transform: rotate(225deg) translateY(-1px); }
.menu-panel {
  position: absolute;
  right: 0;
  top: calc(100% + .4rem);
  min-width: 12.5rem;
  padding: .35rem;
  display: grid;
  gap: .1rem;
  background: rgba(255,255,255,.96);
  border: 1px solid rgba(45, 78, 72, .1);
  border-radius: 12px;
  box-shadow: 0 16px 40px rgba(22, 40, 36, .14);
  animation: menuIn .16s ease-out;
  z-index: 40;
}
.menu-panel a,
.menu-panel button {
  display: flex;
  width: 100%;
  align-items: center;
  justify-content: space-between;
  gap: .75rem;
  text-align: left;
  padding: .55rem .7rem;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--wsp-ink);
  font: inherit;
  font-weight: 500;
  text-decoration: none;
  cursor: pointer;
}
.menu-panel a:hover,
.menu-panel button:hover {
  background: rgba(215,239,232,.65);
}
.menu-panel a.router-link-active {
  background: rgba(215,239,232,.9);
  color: var(--wsp-accent-ink);
}
.count-badge {
  min-width: 1.25rem;
  height: 1.25rem;
  padding: 0 .35rem;
  border-radius: 999px;
  display: inline-grid;
  place-items: center;
  font-size: .72rem;
  font-weight: 700;
  line-height: 1;
  color: #fff;
  background: #c45b5b;
}
.menu-panel .danger {
  color: #9a4050;
  margin-top: .15rem;
  border-top: 1px solid rgba(45, 78, 72, .08);
  border-radius: 0 0 8px 8px;
  justify-content: flex-start;
}
@keyframes menuIn {
  from { opacity: 0; transform: translateY(-4px); }
  to { opacity: 1; transform: translateY(0); }
}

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
@media (max-width: 720px) {
  .name { max-width: 9.5rem; }
  .menu-label { display: none; }
  .menu-btn {
    width: 2.35rem;
    height: 2.35rem;
    justify-content: center;
    padding: 0;
  }
  .menu-label-wrap {
    position: absolute;
    top: .35rem;
    right: .35rem;
  }
  .menu-dot {
    width: .4rem;
    height: .4rem;
  }
  .chev { margin: 0; }
  nav { font-size: .88rem; }
  .langs { border-left: 0; padding-left: .2rem; margin-left: .1rem; }
}
@media (prefers-reduced-motion: reduce) {
  .menu-panel { animation: none; }
  .chev { transition: none; }
}
</style>
