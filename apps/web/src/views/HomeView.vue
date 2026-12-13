<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '../stores/auth'
import { api } from '../api/client'
import ContactFormModal from '../components/ContactFormModal.vue'
import { TABLE_TENNIS_SPORT_ID } from '../constants/sports'

const { t, locale } = useI18n()
const auth = useAuthStore()
const stats = ref({ athletes: 0, countries: 0, cities: 0, sports: 0, partnerships: 0 })
const highlights = ref({
  latestMembers: [] as any[],
  latestAthletes: [] as any[],
  latestCoaches: [] as any[],
  topAthletes: [] as any[],
  topCoaches: [] as any[],
})
const contactOpen = ref(false)
const myProfileId = ref<string | null>(null)
const recentPage = ref(0)
const recentTrack = ref<HTMLElement | null>(null)
const requestBusy = ref<string | null>(null)
const requestNote = ref('')
const requestError = ref('')
const pageSize = 5

const locName = (l: any) => {
  if (!l) return ''
  return locale.value === 'tr' ? l.nameTr : l.nameEn
}

const formatWhen = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      dateStyle: 'medium',
    })
  } catch {
    return iso
  }
}

const formatRating = (n: number) => {
  const v = Number(n) || 0
  return v.toLocaleString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
    minimumFractionDigits: 1,
    maximumFractionDigits: 1,
  })
}

function roleLabel(m: any) {
  if (m.isCoach && m.isAthlete) return t('roles.badgeBoth')
  if (m.isCoach) return t('roles.badgeCoach')
  return t('roles.badgeAthlete')
}

const recentMembers = computed(() => highlights.value.latestMembers || [])
const recentPageCount = computed(() => Math.max(1, Math.ceil(recentMembers.value.length / pageSize)))
const recentPages = computed(() => {
  const pages: any[][] = []
  const list = recentMembers.value
  for (let i = 0; i < list.length; i += pageSize) pages.push(list.slice(i, i + pageSize))
  if (!pages.length) pages.push([])
  return pages
})

function goRecentPage(i: number) {
  const max = recentPageCount.value - 1
  recentPage.value = Math.max(0, Math.min(max, i))
  nextTick(() => {
    const el = recentTrack.value
    if (!el) return
    const pageEl = el.children[recentPage.value] as HTMLElement | undefined
    pageEl?.scrollIntoView({ behavior: 'smooth', inline: 'start', block: 'nearest' })
  })
}

function onRecentScroll() {
  const el = recentTrack.value
  if (!el || !el.clientWidth) return
  const idx = Math.round(el.scrollLeft / el.clientWidth)
  if (idx !== recentPage.value && idx >= 0 && idx < recentPageCount.value) recentPage.value = idx
}

async function sendPartnerRequest(m: any) {
  requestError.value = ''
  requestNote.value = ''
  if (!auth.isAuthenticated) return
  if (myProfileId.value && m.id === myProfileId.value) {
    requestError.value = t('home.requestSelf')
    return
  }
  requestBusy.value = m.id
  try {
    const res = await api<any>('/api/partners/requests', {
      method: 'POST',
      body: JSON.stringify({
        toUserProfileId: m.id,
        sportId: m.sportId || TABLE_TENNIS_SPORT_ID,
        intent: m.isCoach && !m.isAthlete ? 'Contact' : 'Partner',
        message: '',
      }),
    })
    m.requestSent = true
    m.pendingRequestId = res.id
    requestNote.value = t('home.requestSent')
  } catch (e: any) {
    requestError.value = e.message || t('home.requestFailed')
  } finally {
    requestBusy.value = null
  }
}

onMounted(async () => {
  try {
    stats.value = await api('/api/stats')
  } catch {
    /* keep zeros */
  }
  try {
    const data = await api<any>('/api/feed/highlights?take=25')
    highlights.value = {
      latestMembers: data.latestMembers || [],
      latestAthletes: data.latestAthletes || [],
      latestCoaches: data.latestCoaches || [],
      topAthletes: data.topAthletes || [],
      topCoaches: data.topCoaches || [],
    }
  } catch {
    /* keep empty */
  }
  if (auth.isAuthenticated) {
    try {
      const me = await api<any>('/api/profiles/me')
      myProfileId.value = me.id || null
    } catch {
      myProfileId.value = null
    }
  }
})

watch(recentPageCount, () => {
  if (recentPage.value >= recentPageCount.value) goRecentPage(0)
})

function openUrgentWidget() {
  window.dispatchEvent(new CustomEvent('wsp-open-urgent-widget'))
}
</script>

<template>
  <div class="home">
    <section class="urgent-promo" :aria-label="t('urgent.promoTitle')">
      <div class="urgent-promo-inner wsp-rise">
        <div class="urgent-promo-copy">
          <p class="urgent-promo-kicker">{{ t('urgent.promoKicker') }}</p>
          <h2>{{ t('urgent.promoTitle') }}</h2>
          <p>{{ t('urgent.promoLead') }}</p>
        </div>
        <div class="urgent-promo-actions">
          <button class="wsp-btn urgent-promo-cta" type="button" @click="openUrgentWidget">
            {{ t('urgent.openWidget') }}
          </button>
          <router-link v-if="!auth.isAuthenticated" class="wsp-btn ghost" to="/register">
            {{ t('urgent.join') }}
          </router-link>
          <router-link v-else class="wsp-btn ghost" to="/search">
            {{ t('urgent.searchNow') }}
          </router-link>
        </div>
      </div>
    </section>

    <section class="hero" aria-label="hero">
      <img
        class="hero-media"
        src="/images/hero-table-tennis.jpg"
        alt=""
        width="1920"
        height="1080"
        fetchpriority="high"
        decoding="async"
      />
      <div class="hero-veil" aria-hidden="true" />
      <div class="hero-copy wsp-rise">
        <p class="brand-line">
          <span class="brand-name">{{ t('brand') }}</span>
          <span class="brand-sub">{{ t('brandSub') }}</span>
        </p>
        <h1>{{ t('tagline') }}</h1>
        <p class="lead">{{ auth.isAuthenticated ? t('home.loggedLead') : t('home.lead') }}</p>
        <div class="actions">
          <router-link class="wsp-btn" :to="auth.isAuthenticated ? '/search' : '/register'">
            {{ auth.isAuthenticated ? t('home.ctaSearch') : t('home.cta') }}
          </router-link>
          <router-link v-if="!auth.isAuthenticated" class="wsp-btn ghost" to="/login">{{ t('nav.login') }}</router-link>
          <button v-else class="wsp-btn ghost" type="button" @click="contactOpen = true">{{ t('contact.openForm') }}</button>
        </div>
      </div>
    </section>

    <section class="network" :aria-label="t('home.statsTitle')">
      <div class="network-inner wsp-rise">
        <div class="network-copy">
          <h2>{{ t('home.statsTitle') }}</h2>
          <p>{{ t('home.statsSub') }}</p>
        </div>
        <dl class="stat-strip">
          <div>
            <dt>{{ t('home.statAthletes') }}</dt>
            <dd>{{ stats.athletes }}</dd>
          </div>
          <div>
            <dt>{{ t('home.statCountries') }}</dt>
            <dd>{{ stats.countries }}</dd>
          </div>
          <div>
            <dt>{{ t('home.statCities') }}</dt>
            <dd>{{ stats.cities }}</dd>
          </div>
        </dl>
      </div>
    </section>

    <section class="recent" :aria-label="t('home.recentTitle')">
      <div class="recent-inner wsp-rise">
        <header class="recent-head">
          <div>
            <p class="recent-kicker">{{ t('home.recentKicker') }}</p>
            <h2>{{ t('home.recentTitle') }}</h2>
            <p>{{ t('home.recentSub') }}</p>
          </div>
          <div class="recent-nav" v-if="recentMembers.length">
            <button
              type="button"
              class="nav-btn"
              :disabled="recentPage <= 0"
              :aria-label="t('home.recentPrev')"
              @click="goRecentPage(recentPage - 1)"
            >
              ‹
            </button>
            <span class="page-indicator">{{ recentPage + 1 }} / {{ recentPageCount }}</span>
            <button
              type="button"
              class="nav-btn"
              :disabled="recentPage >= recentPageCount - 1"
              :aria-label="t('home.recentNext')"
              @click="goRecentPage(recentPage + 1)"
            >
              ›
            </button>
          </div>
        </header>

        <p v-if="requestNote" class="wsp-ok flash">{{ requestNote }}</p>
        <p v-if="requestError" class="wsp-err flash">{{ requestError }}</p>

        <div
          v-if="recentMembers.length"
          ref="recentTrack"
          class="recent-track"
          @scroll.passive="onRecentScroll"
        >
          <div v-for="(page, pi) in recentPages" :key="`rp-${pi}`" class="recent-page">
            <article v-for="m in page" :key="m.id" class="member-card">
              <div class="member-top">
                <span class="city-pill" :title="locName(m.location) || t('home.cityUnknown')">
                  {{ locName(m.location) || t('home.cityUnknown') }}
                </span>
                <span class="role-chip">{{ roleLabel(m) }}</span>
              </div>
              <h3>{{ m.displayName }}</h3>
              <p class="meta">
                <span v-if="m.level">{{ t('home.feedLevel') }} {{ m.level }}</span>
                <span v-if="m.level && m.createdAt"> · </span>
                <time v-if="m.createdAt" :datetime="m.createdAt">{{ formatWhen(m.createdAt) }}</time>
              </p>
              <div class="member-actions">
                <template v-if="auth.isAuthenticated">
                  <button
                    v-if="!m.requestSent"
                    type="button"
                    class="wsp-btn member-cta"
                    :disabled="requestBusy === m.id || m.id === myProfileId"
                    @click="sendPartnerRequest(m)"
                  >
                    {{ requestBusy === m.id ? '…' : t('home.requestCta') }}
                  </button>
                  <span v-else class="sent">{{ t('home.requestSentShort') }}</span>
                </template>
                <router-link
                  v-else
                  class="wsp-btn member-cta"
                  :to="{ name: 'login', query: { redirect: '/' } }"
                >
                  {{ t('home.requestLogin') }}
                </router-link>
              </div>
            </article>
          </div>
        </div>
        <p v-else class="empty">{{ t('home.listEmpty') }}</p>

        <div v-if="recentPageCount > 1" class="dots" role="tablist" :aria-label="t('home.recentPages')">
          <button
            v-for="i in recentPageCount"
            :key="`dot-${i}`"
            type="button"
            class="dot"
            :class="{ active: i - 1 === recentPage }"
            :aria-label="t('home.recentPageN', { n: i })"
            @click="goRecentPage(i - 1)"
          />
        </div>
      </div>
    </section>

    <section class="advertise" :aria-label="t('home.advertiseTitle')">
      <div class="advertise-inner wsp-rise">
        <div class="advertise-copy">
          <p class="advertise-kicker">{{ t('home.advertiseKicker') }}</p>
          <h2>{{ t('home.advertiseTitle') }}</h2>
          <p>{{ t('home.advertiseLead') }}</p>
        </div>
        <router-link class="wsp-btn advertise-cta" to="/contact">{{ t('home.advertiseCta') }}</router-link>
      </div>
    </section>

    <section class="highlights" :aria-label="t('home.highlightsTitle')">
      <div class="highlights-inner wsp-rise">
        <header class="section-head">
          <div>
            <h2>{{ t('home.highlightsTitle') }}</h2>
            <p>{{ t('home.highlightsSub') }}</p>
          </div>
          <router-link v-if="auth.isAuthenticated" class="text-link" to="/search">{{ t('home.ctaSearch') }}</router-link>
          <router-link v-else class="text-link" to="/register">{{ t('nav.register') }}</router-link>
        </header>

        <div class="boards">
          <article class="board">
            <h3>{{ t('home.latestAthletes') }}</h3>
            <ol v-if="highlights.latestAthletes.length">
              <li v-for="(m, i) in highlights.latestAthletes" :key="`la-${m.id}`">
                <span class="rank">{{ i + 1 }}</span>
                <div class="who">
                  <strong>{{ m.displayName }}</strong>
                  <p>
                    <span v-if="locName(m.location)">{{ locName(m.location) }}</span>
                    <span v-if="m.level"> · {{ t('home.feedLevel') }} {{ m.level }}</span>
                  </p>
                </div>
                <time :datetime="m.createdAt">{{ formatWhen(m.createdAt) }}</time>
              </li>
            </ol>
            <p v-else class="empty">{{ t('home.listEmpty') }}</p>
          </article>

          <article class="board">
            <h3>{{ t('home.latestCoaches') }}</h3>
            <ol v-if="highlights.latestCoaches.length">
              <li v-for="(m, i) in highlights.latestCoaches" :key="`lc-${m.id}`">
                <span class="rank">{{ i + 1 }}</span>
                <div class="who">
                  <strong>{{ m.displayName }}</strong>
                  <p>
                    <span v-if="locName(m.location)">{{ locName(m.location) }}</span>
                    <span v-if="m.level"> · {{ t('home.feedLevel') }} {{ m.level }}</span>
                  </p>
                </div>
                <time :datetime="m.createdAt">{{ formatWhen(m.createdAt) }}</time>
              </li>
            </ol>
            <p v-else class="empty">{{ t('home.listEmpty') }}</p>
          </article>

          <article class="board">
            <h3>{{ t('home.topAthletes') }}</h3>
            <ol v-if="highlights.topAthletes.length">
              <li v-for="(m, i) in highlights.topAthletes" :key="`ta-${m.id}`">
                <span class="rank">{{ i + 1 }}</span>
                <div class="who">
                  <strong>{{ m.displayName }}</strong>
                  <p>{{ t('home.ratingsCount', { n: m.ratingCount }) }}</p>
                </div>
                <span class="score" :title="t('home.rating')">{{ formatRating(m.overallRating) }}</span>
              </li>
            </ol>
            <p v-else class="empty">{{ t('home.listEmpty') }}</p>
          </article>

          <article class="board">
            <h3>{{ t('home.topCoaches') }}</h3>
            <ol v-if="highlights.topCoaches.length">
              <li v-for="(m, i) in highlights.topCoaches" :key="`tc-${m.id}`">
                <span class="rank">{{ i + 1 }}</span>
                <div class="who">
                  <strong>{{ m.displayName }}</strong>
                  <p>{{ t('home.ratingsCount', { n: m.ratingCount }) }}</p>
                </div>
                <span class="score" :title="t('home.rating')">{{ formatRating(m.overallRating) }}</span>
              </li>
            </ol>
            <p v-else class="empty">{{ t('home.listEmpty') }}</p>
          </article>
        </div>
      </div>
    </section>

    <section class="moment" :aria-label="t('home.momentTitle')">
      <img
        class="moment-media"
        src="/images/partners-arrival.jpg"
        alt=""
        width="1600"
        height="900"
        loading="lazy"
        decoding="async"
      />
      <div class="moment-veil" aria-hidden="true" />
      <div class="moment-copy">
        <h2>{{ t('home.momentTitle') }}</h2>
        <p>{{ t('home.momentLead') }}</p>
        <router-link class="wsp-btn" :to="auth.isAuthenticated ? '/search' : '/register'">
          {{ auth.isAuthenticated ? t('home.ctaSearch') : t('home.cta') }}
        </router-link>
      </div>
    </section>

    <section class="contact-band" :aria-label="t('contact.title')">
      <div class="contact-inner wsp-rise">
        <div class="contact-copy">
          <p class="eyebrow">{{ t('nav.contact') }}</p>
          <h2>{{ t('contact.title') }}</h2>
          <p>{{ t('contact.lead') }}</p>
          <div class="contact-actions">
            <button class="wsp-btn" type="button" @click="contactOpen = true">{{ t('contact.openForm') }}</button>
            <router-link class="wsp-btn ghost" to="/contact">{{ t('contact.more') }}</router-link>
          </div>
        </div>
        <a
          class="ig"
          href="https://www.instagram.com/masatenisicamiasi/"
          target="_blank"
          rel="noopener noreferrer"
        >
          <span class="ig-kicker">Instagram</span>
          <strong>@masatenisicamiasi</strong>
        </a>
      </div>
    </section>

    <ContactFormModal v-model:open="contactOpen" />
  </div>
</template>

<style scoped>
.home { display: grid; gap: 0; }

.urgent-promo {
  background: linear-gradient(100deg, #163530 0%, #2a5f56 55%, #3f756c 100%);
  color: #f4faf8;
}
.urgent-promo-inner {
  max-width: 1120px;
  margin: 0 auto;
  padding: clamp(1.1rem, 2.8vw, 1.55rem) clamp(1.15rem, 3vw, 1.7rem);
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem 1.4rem;
}
.urgent-promo-copy { display: grid; gap: .3rem; max-width: 38rem; }
.urgent-promo-kicker {
  margin: 0;
  font-size: .72rem;
  font-weight: 700;
  letter-spacing: .1em;
  text-transform: uppercase;
  color: rgba(214, 236, 230, .9);
}
.urgent-promo-copy h2 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.2rem, 2.4vw, 1.55rem);
}
.urgent-promo-copy p { margin: 0; color: rgba(244, 250, 248, .86); line-height: 1.45; }
.urgent-promo-actions { display: flex; flex-wrap: wrap; gap: .55rem; }
.urgent-promo-cta { background: #fff; color: var(--wsp-accent-ink); }

.hero {
  position: relative;
  min-height: clamp(420px, 72vh, 640px);
  display: grid;
  align-items: end;
  overflow: hidden;
  isolation: isolate;
}
.hero-media {
  position: absolute; inset: 0; width: 100%; height: 100%;
  object-fit: cover; object-position: center 40%; z-index: 0;
}
.hero-veil {
  position: absolute; inset: 0; z-index: 1;
  background:
    linear-gradient(105deg, rgba(16, 32, 30, .78) 0%, rgba(16, 32, 30, .42) 48%, rgba(16, 32, 30, .18) 100%),
    linear-gradient(0deg, rgba(16, 32, 30, .55), transparent 42%);
}
.hero-copy {
  position: relative; z-index: 2;
  max-width: 1120px; width: 100%; margin: 0 auto;
  padding: clamp(2rem, 6vw, 4.2rem) clamp(1.15rem, 3vw, 1.7rem);
  color: #f4faf8; display: grid; gap: .85rem; justify-items: start;
}
.brand-line { display: grid; gap: .15rem; margin: 0; }
.brand-name {
  font-family: var(--font-display);
  font-size: clamp(1.85rem, 4.2vw, 2.85rem);
  font-weight: 700; letter-spacing: -.02em; line-height: 1.05;
}
.brand-sub {
  font-size: clamp(1.15rem, 2.2vw, 1.55rem);
  font-weight: 500; color: rgba(214, 236, 230, .95);
  max-width: 28ch; line-height: 1.35;
}
.hero h1 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.55rem, 3.2vw, 2.35rem);
  font-weight: 600; letter-spacing: -.015em; max-width: 18ch; line-height: 1.15;
}
.lead {
  max-width: min(34rem, 100%);
  color: rgba(244, 250, 248, .82);
  line-height: 1.65; margin: 0;
  font-size: clamp(1rem, 1.45vw, 1.08rem);
}
.actions { display: flex; flex-wrap: wrap; gap: .75rem; margin-top: .35rem; }
.hero .wsp-btn { min-width: 9.5rem; }
.hero .wsp-btn.ghost {
  background: rgba(255,255,255,.12);
  color: #fff;
  border: 1px solid rgba(255,255,255,.28);
  backdrop-filter: blur(10px);
}
.hero .wsp-btn.ghost:hover { background: rgba(255,255,255,.2); }

.network {
  background:
    linear-gradient(180deg, rgba(36, 58, 54, .04), transparent 40%),
    linear-gradient(120deg, rgba(95, 158, 148, .08), rgba(142, 182, 201, .06));
  border-block: 1px solid rgba(45, 78, 72, .08);
}
.network-inner {
  max-width: 1120px; margin: 0 auto;
  padding: clamp(1.6rem, 3.5vw, 2.4rem) clamp(1.15rem, 3vw, 1.7rem);
  display: grid; gap: 1.25rem;
  grid-template-columns: minmax(0, 1.1fr) minmax(0, 1fr);
  align-items: end;
}
.network-copy h2 {
  margin: 0 0 .35rem;
  font-family: var(--font-display);
  font-size: clamp(1.35rem, 2.4vw, 1.7rem);
  letter-spacing: -.01em;
}
.network-copy p { margin: 0; color: var(--wsp-muted); max-width: 32rem; line-height: 1.55; }
.stat-strip {
  margin: 0; display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: .35rem 1rem;
}
.stat-strip div { padding: .15rem 0 .15rem .9rem; border-left: 2px solid rgba(63, 117, 108, .35); }
.stat-strip dt {
  margin: 0; font-size: .78rem; font-weight: 600;
  letter-spacing: .04em; text-transform: uppercase; color: var(--wsp-muted);
}
.stat-strip dd {
  margin: .15rem 0 0;
  font-family: var(--font-display);
  font-size: clamp(1.55rem, 3vw, 2.1rem);
  font-weight: 700; color: var(--wsp-accent-strong); line-height: 1.1;
}

.recent {
  position: relative;
  overflow: hidden;
  background:
    radial-gradient(ellipse 70% 80% at 0% 0%, rgba(95, 158, 148, .16), transparent 55%),
    radial-gradient(ellipse 50% 60% at 100% 100%, rgba(142, 182, 201, .14), transparent 50%),
    linear-gradient(180deg, #f3f8f6, #e8f1ee);
  border-bottom: 1px solid rgba(45, 78, 72, .08);
}
.recent-inner {
  max-width: 1120px; margin: 0 auto;
  padding: clamp(1.8rem, 4vw, 2.8rem) clamp(1.15rem, 3vw, 1.7rem);
  display: grid; gap: 1.1rem;
}
.recent-head {
  display: flex; justify-content: space-between; gap: 1rem;
  align-items: end; flex-wrap: wrap;
}
.recent-kicker {
  margin: 0 0 .25rem;
  font-size: .74rem; font-weight: 700;
  letter-spacing: .1em; text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.recent-head h2 {
  margin: 0 0 .3rem;
  font-family: var(--font-display);
  font-size: clamp(1.45rem, 2.8vw, 1.95rem);
  letter-spacing: -.015em;
}
.recent-head p { margin: 0; color: var(--wsp-muted); max-width: 40rem; line-height: 1.5; }
.recent-nav { display: flex; align-items: center; gap: .55rem; }
.nav-btn {
  width: 2.4rem; height: 2.4rem; border-radius: 999px;
  border: 1px solid rgba(63, 117, 108, .28);
  background: #fff; color: var(--wsp-accent-ink);
  font-size: 1.35rem; line-height: 1; cursor: pointer;
}
.nav-btn:disabled { opacity: .35; cursor: default; }
.nav-btn:not(:disabled):hover { background: rgba(95, 158, 148, .12); }
.page-indicator {
  font-weight: 650; font-size: .9rem; color: var(--wsp-accent-ink);
  min-width: 3.5rem; text-align: center;
}
.flash { margin: 0; }
.recent-track {
  display: grid;
  grid-auto-flow: column;
  grid-auto-columns: 100%;
  gap: 0;
  overflow-x: auto;
  scroll-snap-type: x mandatory;
  scrollbar-width: none;
  -webkit-overflow-scrolling: touch;
}
.recent-track::-webkit-scrollbar { display: none; }
.recent-page {
  scroll-snap-align: start;
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: .85rem;
  min-width: 100%;
  padding: .15rem 0 .35rem;
}
.member-card {
  display: grid;
  gap: .55rem;
  align-content: start;
  padding: 1rem .95rem 1.05rem;
  border-radius: 16px;
  background: #fff;
  border: 1px solid rgba(63, 117, 108, .14);
  box-shadow: 0 10px 28px rgba(24, 48, 44, .06);
  transition: transform .2s ease, box-shadow .2s ease;
}
.member-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 14px 34px rgba(24, 48, 44, .1);
}
.member-top { display: flex; flex-wrap: wrap; gap: .35rem; }
.city-pill {
  display: inline-flex; align-items: center;
  max-width: 100%;
  padding: .22rem .55rem;
  border-radius: 999px;
  background: linear-gradient(120deg, rgba(63, 117, 108, .16), rgba(142, 182, 201, .22));
  color: var(--wsp-accent-ink);
  font-size: .74rem; font-weight: 700;
  letter-spacing: .02em;
  white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
}
.role-chip {
  display: inline-flex; align-items: center;
  padding: .22rem .5rem;
  border-radius: 999px;
  background: rgba(36, 58, 54, .06);
  color: var(--wsp-muted);
  font-size: .72rem; font-weight: 650;
}
.member-card h3 {
  margin: 0;
  font-family: var(--font-display);
  font-size: 1.12rem;
  line-height: 1.2;
  letter-spacing: -.01em;
}
.meta { margin: 0; color: var(--wsp-muted); font-size: .84rem; line-height: 1.35; }
.member-actions { margin-top: .15rem; }
.member-cta {
  width: 100%;
  min-height: 2.35rem;
  font-size: .88rem;
}
.sent {
  display: block;
  text-align: center;
  font-size: .86rem;
  font-weight: 650;
  color: var(--wsp-accent-strong);
  padding: .45rem 0;
}
.dots { display: flex; justify-content: center; gap: .4rem; }
.dot {
  width: .55rem; height: .55rem; border-radius: 999px;
  border: 0; padding: 0; cursor: pointer;
  background: rgba(63, 117, 108, .28);
}
.dot.active { background: var(--wsp-accent-strong); width: 1.15rem; }

.advertise {
  position: relative; overflow: hidden; isolation: isolate;
  background: linear-gradient(118deg, #1a3d38 0%, #2f6b62 42%, #3f756c 68%, #4a8a7e 100%);
  color: #f4faf8;
}
.advertise::before {
  content: ''; position: absolute; inset: 0; z-index: 0;
  background:
    radial-gradient(ellipse 55% 80% at 92% 50%, rgba(142, 182, 201, .28), transparent 58%),
    radial-gradient(ellipse 40% 70% at 8% 80%, rgba(95, 158, 148, .35), transparent 50%);
  pointer-events: none;
}
.advertise-inner {
  position: relative; z-index: 1;
  max-width: 1120px; margin: 0 auto;
  padding: clamp(1.55rem, 3.6vw, 2.35rem) clamp(1.15rem, 3vw, 1.7rem);
  display: flex; flex-wrap: wrap; align-items: center;
  justify-content: space-between; gap: 1.1rem 1.6rem;
}
.advertise-copy { display: grid; gap: .4rem; max-width: 40rem; }
.advertise-kicker {
  margin: 0; font-size: .74rem; font-weight: 700;
  letter-spacing: .1em; text-transform: uppercase; color: rgba(214, 236, 230, .88);
}
.advertise-copy h2 {
  margin: 0; font-family: var(--font-display);
  font-size: clamp(1.4rem, 2.8vw, 1.95rem);
  letter-spacing: -.015em; color: #fff; line-height: 1.15;
}
.advertise-copy p {
  margin: 0; color: rgba(244, 250, 248, .86); line-height: 1.55;
  font-size: clamp(.95rem, 1.4vw, 1.05rem); max-width: 36rem;
}
.advertise-cta {
  flex: 0 0 auto; background: #fff; color: var(--wsp-accent-ink);
  min-width: 9.5rem; box-shadow: 0 8px 24px rgba(12, 28, 26, .18);
  animation: advertiseGlow 2.8s ease-in-out infinite;
}
.advertise-cta:hover { background: #f0faf7; color: #122824; }
@keyframes advertiseGlow {
  0%, 100% { box-shadow: 0 8px 24px rgba(12, 28, 26, .18); }
  50% { box-shadow: 0 10px 32px rgba(214, 236, 230, .45), 0 8px 24px rgba(12, 28, 26, .22); }
}

.highlights { padding: clamp(1.8rem, 4vw, 2.8rem) clamp(1.15rem, 3vw, 1.7rem); }
.highlights-inner { max-width: 1120px; margin: 0 auto; display: grid; gap: 1.25rem; }
.section-head {
  display: flex; justify-content: space-between; gap: 1rem;
  align-items: end; flex-wrap: wrap;
}
.section-head h2 {
  margin: 0 0 .3rem; font-family: var(--font-display);
  font-size: clamp(1.3rem, 2.3vw, 1.6rem);
}
.section-head p { margin: 0; color: var(--wsp-muted); max-width: 40rem; line-height: 1.5; }
.text-link {
  color: var(--wsp-accent-strong); font-weight: 600;
  text-decoration: none; white-space: nowrap;
}
.text-link:hover { text-decoration: underline; }
.boards {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1.15rem 1.4rem;
}
.board h3 {
  margin: 0 0 .65rem; font-size: .95rem; font-weight: 700;
  letter-spacing: .02em; color: var(--wsp-accent-ink);
}
.board ol {
  list-style: none; margin: 0; padding: 0;
  border-top: 1px solid rgba(45, 78, 72, .1);
}
.board li {
  display: grid;
  grid-template-columns: 1.6rem minmax(0, 1fr) auto;
  gap: .55rem .7rem; align-items: center;
  padding: .7rem 0;
  border-bottom: 1px solid rgba(45, 78, 72, .1);
}
.rank {
  font-family: var(--font-display); font-weight: 700;
  font-size: 1.05rem; color: var(--wsp-accent-strong);
}
.who strong { display: block; font-size: .98rem; line-height: 1.25; }
.who p { margin: .2rem 0 0; color: var(--wsp-muted); font-size: .84rem; line-height: 1.35; }
.board time, .score {
  color: var(--wsp-muted); font-size: .86rem; font-weight: 600; white-space: nowrap;
}
.score {
  color: var(--wsp-accent-strong);
  font-family: var(--font-display); font-size: 1.1rem;
}
.empty { margin: 0; color: var(--wsp-muted); padding: .85rem 0; font-size: .92rem; }

.moment {
  position: relative; min-height: clamp(280px, 46vw, 400px);
  overflow: hidden; display: grid; align-items: end; isolation: isolate;
}
.moment-media {
  position: absolute; inset: 0; width: 100%; height: 100%;
  object-fit: cover; object-position: center 42%; z-index: 0;
}
.moment-veil {
  position: absolute; inset: 0; z-index: 1;
  background: linear-gradient(18deg, rgba(18, 34, 32, .78) 0%, rgba(18, 34, 32, .35) 55%, rgba(18, 34, 32, .15) 100%);
}
.moment-copy {
  position: relative; z-index: 2;
  max-width: 1120px; width: 100%; margin: 0 auto;
  padding: clamp(1.8rem, 4vw, 3rem) clamp(1.15rem, 3vw, 1.7rem);
  color: #f4faf8; display: grid; gap: .7rem; justify-items: start;
}
.moment-copy h2 {
  margin: 0; font-family: var(--font-display);
  font-size: clamp(1.45rem, 3vw, 2.1rem);
}
.moment-copy p { margin: 0; max-width: 34rem; line-height: 1.55; color: rgba(244, 250, 248, .88); }

.contact-band {
  background: linear-gradient(180deg, #f7fbfa, #eef5f3);
  border-top: 1px solid rgba(45, 78, 72, .08);
}
.contact-inner {
  max-width: 1120px; margin: 0 auto;
  padding: clamp(1.6rem, 3.5vw, 2.4rem) clamp(1.15rem, 3vw, 1.7rem);
  display: grid; gap: 1.2rem;
  grid-template-columns: minmax(0, 1.2fr) minmax(0, .8fr);
  align-items: center;
}
.contact-copy .eyebrow {
  margin: 0 0 .25rem; color: var(--wsp-accent-strong);
  font-size: .74rem; font-weight: 700; letter-spacing: .08em; text-transform: uppercase;
}
.contact-copy h2 { margin: 0 0 .35rem; font-family: var(--font-display); font-size: 1.45rem; }
.contact-copy p { margin: 0 0 .85rem; color: var(--wsp-muted); line-height: 1.5; }
.contact-actions { display: flex; flex-wrap: wrap; gap: .55rem; }
.ig {
  display: grid; gap: .2rem; padding: 1rem 1.1rem; border-radius: 14px;
  background: #fff; border: 1px solid rgba(63, 117, 108, .14);
  text-decoration: none; color: inherit;
}
.ig-kicker { font-size: .72rem; font-weight: 700; letter-spacing: .08em; text-transform: uppercase; color: var(--wsp-muted); }

@media (max-width: 980px) {
  .network-inner, .contact-inner { grid-template-columns: 1fr; }
  .recent-page { grid-template-columns: repeat(3, minmax(0, 1fr)); }
  .boards { grid-template-columns: 1fr; }
  .urgent-promo-cta, .urgent-promo-actions .wsp-btn { width: 100%; text-align: center; }
}
@media (max-width: 680px) {
  .recent-page { grid-template-columns: repeat(2, minmax(0, 1fr)); }
  .stat-strip { grid-template-columns: repeat(3, minmax(0, 1fr)); gap: .5rem; }
}
@media (max-width: 420px) {
  .recent-page { grid-template-columns: 1fr; }
}
</style>
