<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '../stores/auth'
import { api } from '../api/client'
import ContactFormModal from '../components/ContactFormModal.vue'

const { t, locale } = useI18n()
const auth = useAuthStore()
const stats = ref({ athletes: 0, countries: 0, cities: 0, sports: 0, partnerships: 0 })
const highlights = ref({
  latestAthletes: [] as any[],
  latestCoaches: [] as any[],
  topAthletes: [] as any[],
  topCoaches: [] as any[],
})
const contactOpen = ref(false)

function openUrgentWidget() {
  window.dispatchEvent(new CustomEvent('wsp-open-urgent-widget'))
}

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

const HOME_CACHE_KEY = 'wsp-home-snapshot-v1'

function readLocalHome() {
  try {
    const raw = sessionStorage.getItem(HOME_CACHE_KEY)
    if (!raw) return null
    return JSON.parse(raw)
  } catch {
    return null
  }
}

function writeLocalHome(payload: unknown) {
  try {
    sessionStorage.setItem(HOME_CACHE_KEY, JSON.stringify(payload))
  } catch {
    /* quota / private mode */
  }
}

function applyHomePayload(data: any) {
  if (data?.stats) stats.value = data.stats
  const h = data?.highlights || data
  if (!h) return
  highlights.value = {
    latestAthletes: h.latestAthletes || [],
    latestCoaches: h.latestCoaches || [],
    topAthletes: h.topAthletes || [],
    topCoaches: h.topCoaches || [],
  }
}

onMounted(async () => {
  // Instant paint from last visit while network refreshes.
  const cached = readLocalHome()
  if (cached) applyHomePayload(cached)

  try {
    const data = await api<any>('/api/home?take=5')
    applyHomePayload(data)
    writeLocalHome(data)
  } catch {
    if (!cached) {
      try {
        stats.value = await api('/api/stats')
      } catch {
        /* keep zeros */
      }
    }
  }
})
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
          <span>{{ t('contact.igFollow') }}</span>
        </a>
      </div>
    </section>

    <ContactFormModal v-model:open="contactOpen" />
  </div>
</template>

<style scoped>
.home { display: grid; gap: 0; }

.urgent-promo {
  background: linear-gradient(90deg, #12352f 0%, #1f5a51 55%, #2a6e63 100%);
  color: #f4faf8;
}
.urgent-promo-inner {
  max-width: 1120px;
  margin: 0 auto;
  padding: .85rem clamp(1.15rem, 3vw, 1.7rem);
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: .85rem 1.2rem;
}
.urgent-promo-copy {
  display: grid;
  gap: .2rem;
  max-width: 40rem;
}
.urgent-promo-kicker {
  margin: 0;
  font-size: .7rem;
  font-weight: 700;
  letter-spacing: .1em;
  text-transform: uppercase;
  color: rgba(214, 236, 230, .9);
}
.urgent-promo-copy h2 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.05rem, 2.2vw, 1.35rem);
  color: #fff;
  letter-spacing: -.01em;
}
.urgent-promo-copy p {
  margin: 0;
  color: rgba(244, 250, 248, .86);
  font-size: .92rem;
  line-height: 1.45;
}
.urgent-promo-actions {
  display: flex;
  flex-wrap: wrap;
  gap: .5rem;
}
.urgent-promo-cta {
  background: #fff;
  color: var(--wsp-accent-ink);
}

.hero {
  position: relative;
  min-height: clamp(460px, 86vh, 720px);
  display: grid;
  align-items: end;
  overflow: hidden;
  isolation: isolate;
}
.hero-media {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: 68% 28%;
  z-index: 0;
  transform: scale(1.03);
  animation: slowZoom 22s ease-in-out infinite alternate;
}
.hero-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background:
    linear-gradient(105deg, rgba(15, 32, 30, 0.72) 0%, rgba(15, 32, 30, 0.48) 34%, rgba(15, 32, 30, 0.18) 58%, rgba(15, 32, 30, 0.05) 100%),
    linear-gradient(0deg, rgba(15, 32, 30, 0.55) 0%, transparent 42%);
}
.hero-copy {
  position: relative;
  z-index: 2;
  max-width: 1120px;
  width: 100%;
  margin: 0 auto;
  padding: clamp(2.8rem, 7vw, 5.2rem) clamp(1.15rem, 3vw, 1.7rem) clamp(2.2rem, 4.5vw, 3.4rem);
  display: grid;
  gap: 0.85rem;
  color: #f4faf8;
}
@keyframes slowZoom {
  from { transform: scale(1.03); }
  to { transform: scale(1.08); }
}
.brand-line {
  margin: 0;
  display: flex;
  flex-wrap: nowrap;
  align-items: baseline;
  gap: 0.7rem;
}
.brand-name {
  font-family: var(--font-display);
  font-size: clamp(2rem, 4.6vw, 3.4rem);
  font-weight: 700;
  line-height: 1.05;
  color: #fff;
  white-space: nowrap;
  letter-spacing: -.02em;
}
.brand-sub {
  flex: 0 0 auto;
  font-size: clamp(0.88rem, 1.35vw, 1.05rem);
  font-weight: 500;
  color: rgba(244, 250, 248, .78);
  white-space: nowrap;
}
h1 {
  margin: 0;
  font-size: clamp(1.15rem, 2.2vw, 1.55rem);
  font-weight: 500;
  color: rgba(214, 236, 230, .95);
  max-width: 28ch;
  line-height: 1.35;
}
.lead {
  max-width: min(34rem, 100%);
  color: rgba(244, 250, 248, .82);
  line-height: 1.65;
  margin: 0;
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
.hero .wsp-btn.ghost:hover {
  background: rgba(255,255,255,.2);
}

.network {
  background:
    linear-gradient(180deg, rgba(36, 58, 54, .04), transparent 40%),
    linear-gradient(120deg, rgba(95, 158, 148, .08), rgba(142, 182, 201, .06));
  border-block: 1px solid rgba(45, 78, 72, .08);
}
.network-inner {
  max-width: 1120px;
  margin: 0 auto;
  padding: clamp(1.6rem, 3.5vw, 2.4rem) clamp(1.15rem, 3vw, 1.7rem);
  display: grid;
  gap: 1.25rem;
  grid-template-columns: minmax(0, 1.1fr) minmax(0, 1fr);
  align-items: end;
}
.network-copy h2 {
  margin: 0 0 .35rem;
  font-family: var(--font-display);
  font-size: clamp(1.35rem, 2.4vw, 1.7rem);
  letter-spacing: -.01em;
}
.network-copy p {
  margin: 0;
  color: var(--wsp-muted);
  max-width: 32rem;
  line-height: 1.55;
}
.stat-strip {
  margin: 0;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: .35rem 1rem;
}
.stat-strip div {
  padding: .15rem 0 .15rem .9rem;
  border-left: 2px solid rgba(63, 117, 108, .35);
}
.stat-strip dt {
  margin: 0;
  font-size: .78rem;
  font-weight: 600;
  letter-spacing: .04em;
  text-transform: uppercase;
  color: var(--wsp-muted);
}
.stat-strip dd {
  margin: .15rem 0 0;
  font-family: var(--font-display);
  font-size: clamp(1.55rem, 3vw, 2.1rem);
  font-weight: 700;
  color: var(--wsp-accent-strong);
  line-height: 1.1;
}

.advertise {
  position: relative;
  overflow: hidden;
  isolation: isolate;
  background:
    linear-gradient(118deg, #1a3d38 0%, #2f6b62 42%, #3f756c 68%, #4a8a7e 100%);
  color: #f4faf8;
}
.advertise::before {
  content: '';
  position: absolute;
  inset: 0;
  z-index: 0;
  background:
    radial-gradient(ellipse 55% 80% at 92% 50%, rgba(142, 182, 201, .28), transparent 58%),
    radial-gradient(ellipse 40% 70% at 8% 80%, rgba(95, 158, 148, .35), transparent 50%);
  pointer-events: none;
}
.advertise-inner {
  position: relative;
  z-index: 1;
  max-width: 1120px;
  margin: 0 auto;
  padding: clamp(1.55rem, 3.6vw, 2.35rem) clamp(1.15rem, 3vw, 1.7rem);
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1.1rem 1.6rem;
}
.advertise-copy {
  display: grid;
  gap: .4rem;
  max-width: 40rem;
}
.advertise-kicker {
  margin: 0;
  font-size: .74rem;
  font-weight: 700;
  letter-spacing: .1em;
  text-transform: uppercase;
  color: rgba(214, 236, 230, .88);
}
.advertise-copy h2 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.4rem, 2.8vw, 1.95rem);
  letter-spacing: -.015em;
  color: #fff;
  line-height: 1.15;
}
.advertise-copy p {
  margin: 0;
  color: rgba(244, 250, 248, .86);
  line-height: 1.55;
  font-size: clamp(.95rem, 1.4vw, 1.05rem);
  max-width: 36rem;
}
.advertise-cta {
  flex: 0 0 auto;
  background: #fff;
  color: var(--wsp-accent-ink);
  min-width: 9.5rem;
  box-shadow: 0 8px 24px rgba(12, 28, 26, .18);
  animation: advertiseGlow 2.8s ease-in-out infinite;
}
.advertise-cta:hover {
  background: #f0faf7;
  color: #122824;
}
@keyframes advertiseGlow {
  0%, 100% { box-shadow: 0 8px 24px rgba(12, 28, 26, .18); }
  50% { box-shadow: 0 10px 32px rgba(214, 236, 230, .45), 0 8px 24px rgba(12, 28, 26, .22); }
}

.highlights {
  padding: clamp(1.8rem, 4vw, 2.8rem) clamp(1.15rem, 3vw, 1.7rem);
}
.highlights-inner {
  max-width: 1120px;
  margin: 0 auto;
  display: grid;
  gap: 1.25rem;
}
.section-head {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  align-items: end;
  flex-wrap: wrap;
}
.section-head h2 {
  margin: 0 0 .3rem;
  font-family: var(--font-display);
  font-size: clamp(1.3rem, 2.3vw, 1.6rem);
}
.section-head p {
  margin: 0;
  color: var(--wsp-muted);
  max-width: 40rem;
  line-height: 1.5;
}
.text-link {
  color: var(--wsp-accent-strong);
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
}
.text-link:hover { text-decoration: underline; }
.boards {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1.15rem 1.4rem;
}
.board h3 {
  margin: 0 0 .65rem;
  font-size: .95rem;
  font-weight: 700;
  letter-spacing: .02em;
  color: var(--wsp-accent-ink);
}
.board ol {
  list-style: none;
  margin: 0;
  padding: 0;
  border-top: 1px solid rgba(45, 78, 72, .1);
}
.board li {
  display: grid;
  grid-template-columns: 1.6rem minmax(0, 1fr) auto;
  gap: .55rem .7rem;
  align-items: center;
  padding: .7rem 0;
  border-bottom: 1px solid rgba(45, 78, 72, .1);
}
.rank {
  font-family: var(--font-display);
  font-weight: 700;
  font-size: 1.05rem;
  color: var(--wsp-accent-strong);
}
.who strong {
  display: block;
  font-size: .98rem;
  line-height: 1.25;
}
.who p {
  margin: .2rem 0 0;
  color: var(--wsp-muted);
  font-size: .84rem;
  line-height: 1.35;
}
.board time,
.score {
  color: var(--wsp-muted);
  font-size: .86rem;
  font-weight: 600;
  white-space: nowrap;
}
.score {
  color: var(--wsp-accent-strong);
  font-family: var(--font-display);
  font-size: 1.1rem;
}
.empty {
  margin: 0;
  color: var(--wsp-muted);
  padding: .85rem 0;
  font-size: .92rem;
}
.moment {
  position: relative;
  min-height: clamp(280px, 46vw, 400px);
  overflow: hidden;
  display: grid;
  align-items: end;
  isolation: isolate;
}
.moment-media {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: center 42%;
  z-index: 0;
}
.moment-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background: linear-gradient(18deg, rgba(18, 34, 32, .78) 0%, rgba(18, 34, 32, .35) 55%, rgba(18, 34, 32, .15) 100%);
}
.moment-copy {
  position: relative;
  z-index: 2;
  max-width: 1120px;
  width: 100%;
  margin: 0 auto;
  padding: clamp(1.8rem, 4vw, 3rem) clamp(1.15rem, 3vw, 1.7rem);
  color: #f4faf8;
  display: grid;
  gap: .7rem;
  justify-items: start;
}
.moment-copy h2 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.45rem, 3vw, 2.1rem);
  color: #f4faf8;
}
.moment-copy p {
  margin: 0;
  max-width: 34rem;
  color: rgba(244,250,248,.88);
  line-height: 1.6;
}
.moment .wsp-btn { margin-top: .2rem; }

.contact-band {
  padding: clamp(1.8rem, 4vw, 2.8rem) clamp(1.15rem, 3vw, 1.7rem) clamp(2.4rem, 5vw, 3.4rem);
  background:
    radial-gradient(ellipse 50% 60% at 90% 20%, rgba(95,158,148,.12), transparent 55%),
    linear-gradient(180deg, transparent, rgba(36, 58, 54, .03));
}
.contact-inner {
  max-width: 1120px;
  margin: 0 auto;
  display: grid;
  grid-template-columns: 1.35fr .65fr;
  gap: 1.4rem;
  align-items: stretch;
}
.contact-copy { display: grid; gap: .55rem; justify-items: start; align-content: start; }
.eyebrow {
  margin: 0;
  font-size: .78rem;
  font-weight: 700;
  letter-spacing: .08em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.contact-copy h2 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.35rem, 2.4vw, 1.75rem);
}
.contact-copy p {
  margin: 0;
  color: var(--wsp-muted);
  max-width: 36rem;
  line-height: 1.6;
}
.contact-actions { display: flex; flex-wrap: wrap; gap: .55rem; margin-top: .35rem; }
.ig {
  display: grid;
  place-content: center;
  gap: .35rem;
  text-decoration: none;
  color: #16352f;
  border-radius: 0;
  padding: 1.2rem 1rem;
  min-height: 150px;
  text-align: center;
  background:
    linear-gradient(145deg, rgba(95,158,148,.18), rgba(142,182,201,.22)),
    linear-gradient(180deg, #e8f3f0, #d5e8e4);
  border: 1px solid rgba(95,158,148,.16);
  transition: transform .2s var(--ease-out);
}
.ig:hover { transform: translateY(-2px); }
.ig-kicker {
  font-size: .72rem;
  font-weight: 700;
  letter-spacing: .08em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.ig strong { font-size: 1.08rem; }
.ig span:last-child { font-size: .9rem; color: #2f4f48; }

@media (max-width: 900px) {
  .hero-media { object-position: 62% 22%; }
  .hero-veil {
    background:
      linear-gradient(180deg, rgba(15,32,30,.45) 0%, rgba(15,32,30,.35) 35%, rgba(15,32,30,.78) 100%);
  }
  .hero { min-height: clamp(500px, 90vh, 680px); }
  .network-inner { grid-template-columns: 1fr; }
  .contact-inner { grid-template-columns: 1fr; }
  .boards { grid-template-columns: 1fr; }
  .advertise-inner { align-items: flex-start; }
}
@media (max-width: 640px) {
  .brand-line { flex-wrap: wrap; }
  .brand-name { white-space: normal; }
  .stat-strip { gap: .75rem; }
  .advertise-cta { width: 100%; text-align: center; }
  .urgent-promo-cta, .urgent-promo-actions .wsp-btn { width: 100%; text-align: center; }
}
@media (prefers-reduced-motion: reduce) {
  .hero-media { animation: none; }
  .ig { transition: none; }
  .advertise-cta { animation: none; }
}
</style>
