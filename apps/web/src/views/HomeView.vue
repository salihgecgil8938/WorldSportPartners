<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '../stores/auth'
import { api } from '../api/client'
import ContactFormModal from '../components/ContactFormModal.vue'

const { t, locale } = useI18n()
const auth = useAuthStore()
const stats = ref({ athletes: 0, countries: 0, cities: 0, sports: 0, partnerships: 0 })
const feed = ref<any[]>([])
const contactOpen = ref(false)

const locName = (l: any) => {
  if (!l) return ''
  return locale.value === 'tr' ? l.nameTr : l.nameEn
}

const formatWhen = (iso: string) => {
  try {
    return new Date(iso).toLocaleString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  } catch {
    return iso
  }
}

onMounted(async () => {
  try {
    stats.value = await api('/api/stats')
  } catch {
    /* keep zeros */
  }
  try {
    feed.value = await api('/api/feed/recent-seekers?take=12')
  } catch {
    feed.value = []
  }
})
</script>

<template>
  <div class="home">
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
          <router-link v-else class="wsp-btn ghost" to="/profile">{{ t('nav.profile') }}</router-link>
        </div>
      </div>
    </section>

    <div class="body">
      <section class="stats wsp-panel wsp-rise" :aria-label="t('home.statsTitle')">
        <header class="stats-head">
          <h2>{{ t('home.statsTitle') }}</h2>
          <p class="wsp-muted">{{ t('home.statsSub') }}</p>
        </header>
        <div class="stat-grid">
          <article>
            <span class="num">{{ stats.athletes }}</span>
            <span class="lbl">{{ t('home.statAthletes') }}</span>
          </article>
          <article>
            <span class="num">{{ stats.countries }}</span>
            <span class="lbl">{{ t('home.statCountries') }}</span>
          </article>
          <article>
            <span class="num">{{ stats.cities }}</span>
            <span class="lbl">{{ t('home.statCities') }}</span>
          </article>
        </div>
      </section>

      <section class="feed wsp-panel wsp-rise" :aria-label="t('home.feedTitle')">
        <header class="stats-head">
          <h2>{{ t('home.feedTitle') }}</h2>
          <p class="wsp-muted">{{ t('home.feedSub') }}</p>
        </header>
        <ul v-if="feed.length" class="feed-list">
          <li v-for="item in feed" :key="`${item.kind}-${item.id}`">
            <div class="feed-top">
              <strong>{{ item.displayName }}</strong>
              <time :datetime="item.createdAt">{{ formatWhen(item.createdAt) }}</time>
            </div>
            <p class="feed-meta">
              <span class="wsp-chip">{{ item.kind === 'availability' ? t('home.feedAvailability') : t('home.feedRequest') }}</span>
              <span>{{ item.sportName }}</span>
              <span v-if="item.level">· {{ t('home.feedLevel') }}: {{ item.level }}</span>
              <span v-if="locName(item.location)">· {{ locName(item.location) }}</span>
            </p>
            <p v-if="item.fromDate || item.toDate" class="wsp-muted detail">
              {{ t('home.feedDates') }}:
              <template v-if="item.fromDate">{{ item.fromDate }}</template>
              <template v-if="item.toDate"> → {{ item.toDate }}</template>
            </p>
            <p v-if="item.preferredVenue" class="wsp-muted detail">{{ t('home.feedVenue') }}: {{ item.preferredVenue }}</p>
            <p v-if="item.note" class="wsp-muted detail">{{ item.note }}</p>
          </li>
        </ul>
        <p v-else class="wsp-empty">{{ t('home.feedEmpty') }}</p>
      </section>
    </div>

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

    <div v-if="auth.isAuthenticated" class="body tail">
      <section class="quick wsp-panel">
        <h2>{{ t('home.quickTitle') }}</h2>
        <div class="wsp-row">
          <router-link class="wsp-btn" to="/search">{{ t('nav.search') }}</router-link>
          <router-link class="wsp-btn ghost" to="/sessions">{{ t('nav.sessions') }}</router-link>
          <router-link class="wsp-btn ghost" to="/messages">{{ t('nav.messages') }}</router-link>
        </div>
      </section>
    </div>

    <section class="home-contact body tail wsp-rise" :aria-label="t('contact.title')">
      <div class="contact-panel wsp-panel">
        <div class="contact-copy">
          <p class="eyebrow">{{ t('nav.contact') }}</p>
          <h2>{{ t('contact.title') }}</h2>
          <p class="wsp-muted">{{ t('contact.lead') }}</p>
          <div class="contact-actions">
            <button class="wsp-btn" type="button" @click="contactOpen = true">{{ t('contact.openForm') }}</button>
            <a
              class="wsp-btn ghost"
              href="https://www.instagram.com/masatenisicamiasi/"
              target="_blank"
              rel="noopener noreferrer"
            >@masatenisicamiasi</a>
            <router-link class="wsp-btn ghost" to="/contact">{{ t('contact.more') }}</router-link>
          </div>
        </div>
        <a
          class="ig-mini"
          href="https://www.instagram.com/masatenisicamiasi/"
          target="_blank"
          rel="noopener noreferrer"
        >
          <strong>{{ t('contact.igTitle') }}</strong>
          <span>{{ t('contact.igFollow') }}</span>
        </a>
      </div>
    </section>

    <ContactFormModal v-model:open="contactOpen" />
  </div>
</template>

<style scoped>
.home { display: grid; gap: 0; }
.home-contact { padding-top: 0; }
.contact-panel {
  display: grid;
  grid-template-columns: 1.3fr .7fr;
  gap: 1rem;
  align-items: stretch;
  padding: 1.2rem 1.25rem;
}
.contact-copy { display: grid; gap: .55rem; justify-items: start; }
.contact-copy .eyebrow {
  margin: 0;
  font-size: .78rem;
  font-weight: 700;
  letter-spacing: .06em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.contact-copy h2 { margin: 0; font-size: clamp(1.25rem, 2.2vw, 1.55rem); }
.contact-actions { display: flex; flex-wrap: wrap; gap: .55rem; margin-top: .25rem; }
.ig-mini {
  display: grid;
  place-content: center;
  gap: .35rem;
  text-decoration: none;
  color: #16352f;
  border-radius: 16px;
  padding: 1rem;
  min-height: 140px;
  background:
    radial-gradient(circle at 18% 20%, rgba(255,255,255,.5), transparent 42%),
    linear-gradient(145deg, #f7d6c8, #c6ebe3 48%, #7eb8b0);
  border: 1px solid rgba(95,158,148,.16);
}
.ig-mini strong { font-size: 1.02rem; }
.ig-mini span { font-size: .88rem; color: #2f4f48; }
@media (max-width: 820px) {
  .contact-panel { grid-template-columns: 1fr; }
}
.hero {
  position: relative;
  min-height: clamp(440px, 82vh, 700px);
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
  transform: scale(1.02);
  animation: slowZoom 20s ease-in-out infinite alternate;
}
.hero-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background:
    linear-gradient(108deg, rgba(247, 251, 250, 0.95) 0%, rgba(247, 251, 250, 0.84) 30%, rgba(247, 251, 250, 0.28) 56%, rgba(247, 251, 250, 0.04) 100%),
    linear-gradient(0deg, rgba(244, 241, 238, 0.5) 0%, transparent 40%);
}
.hero-copy {
  position: relative;
  z-index: 2;
  max-width: 1080px;
  width: 100%;
  margin: 0 auto;
  padding: clamp(2.6rem, 6vw, 5rem) clamp(1.15rem, 3vw, 1.6rem) clamp(2.1rem, 4vw, 3.2rem);
  display: grid;
  gap: 0.9rem;
}
@keyframes slowZoom {
  from { transform: scale(1.02); }
  to { transform: scale(1.07); }
}
.brand-line {
  margin: 0;
  display: flex;
  flex-wrap: nowrap;
  align-items: baseline;
  gap: 0.65rem;
  max-width: min(48rem, 100%);
}
.brand-name {
  font-family: var(--font-display);
  font-size: clamp(1.9rem, 4.2vw, 3.25rem);
  font-weight: 700;
  line-height: 1.08;
  color: var(--wsp-ink);
  white-space: nowrap;
}
.brand-sub {
  flex: 0 0 auto;
  font-size: clamp(0.86rem, 1.3vw, 1rem);
  font-weight: 500;
  line-height: 1.2;
  color: var(--wsp-muted);
  white-space: nowrap;
}
@media (max-width: 640px) {
  .brand-line { flex-wrap: wrap; }
  .brand-name { white-space: normal; }
}
h1 {
  margin: 0;
  font-size: clamp(1.18rem, 2.3vw, 1.7rem);
  font-weight: 500;
  color: var(--wsp-accent-strong);
  max-width: 22ch;
}
.lead {
  max-width: min(34rem, 100%);
  color: var(--wsp-muted);
  line-height: 1.65;
  margin: 0;
  font-size: clamp(1rem, 1.5vw, 1.1rem);
}
.actions { display: flex; flex-wrap: wrap; gap: .8rem; margin-top: .4rem; }
.hero .wsp-btn { min-width: 9.5rem; }
.hero .wsp-btn.ghost {
  background: rgba(255,255,255,.86);
  backdrop-filter: blur(10px);
}

.body {
  display: grid;
  gap: 1.5rem;
  padding: clamp(1.4rem, 3.2vw, 2rem) clamp(1.15rem, 3vw, 1.6rem);
  max-width: 1080px;
  margin: 0 auto;
  width: 100%;
}
.body.tail { padding-bottom: 2.75rem; }

.stats { animation-delay: .08s; }
.stats-head h2 { margin: 0 0 .25rem; font-size: clamp(1.25rem, 2vw, 1.4rem); }
.stats-head p { margin: 0 0 1.15rem; }
.stat-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: .8rem;
}
.stat-grid article {
  padding: 1.05rem .95rem;
  border-radius: 14px;
  background:
    linear-gradient(165deg, rgba(215,239,232,.9), rgba(255,255,255,.62));
  border: 1px solid rgba(95,158,148,.14);
  transition: transform .2s var(--ease-out), box-shadow .2s ease;
}
.stat-grid article:hover {
  transform: translateY(-2px);
  box-shadow: var(--wsp-shadow-sm);
}
.num {
  display: block;
  font-family: var(--font-display);
  font-size: clamp(1.6rem, 3.5vw, 2.3rem);
  font-weight: 700;
  color: var(--wsp-accent-strong);
}
.lbl { color: var(--wsp-muted); font-size: .9rem; font-weight: 500; }

.moment {
  position: relative;
  min-height: clamp(260px, 44vw, 380px);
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
  background: linear-gradient(15deg, rgba(36,48,60,.72) 0%, rgba(36,48,60,.28) 52%, rgba(36,48,60,.12) 100%);
}
.moment-copy {
  position: relative;
  z-index: 2;
  max-width: 1080px;
  width: 100%;
  margin: 0 auto;
  padding: clamp(1.7rem, 4vw, 2.8rem) clamp(1.15rem, 3vw, 1.6rem);
  color: #f7fbfa;
  display: grid;
  gap: .7rem;
  justify-items: start;
}
.moment-copy h2 {
  margin: 0;
  font-size: clamp(1.4rem, 3vw, 2.05rem);
  color: #f7fbfa;
}
.moment-copy p {
  margin: 0;
  max-width: 36rem;
  color: rgba(247,251,250,.9);
  line-height: 1.6;
  font-size: clamp(0.98rem, 1.6vw, 1.08rem);
}
.moment .wsp-btn { margin-top: .25rem; }

.feed { animation-delay: .12s; }
.feed-list {
  list-style: none;
  padding: 0;
  margin: 0;
  display: grid;
  gap: .7rem;
}
.feed-list li {
  padding: .85rem .95rem;
  border-radius: 14px;
  background: linear-gradient(165deg, rgba(255,255,255,.72), rgba(232,245,241,.55));
  border: 1px solid rgba(95,158,148,.12);
}
.feed-top {
  display: flex;
  justify-content: space-between;
  gap: .75rem;
  flex-wrap: wrap;
  align-items: baseline;
}
.feed-top time {
  color: var(--wsp-muted);
  font-size: .86rem;
  font-weight: 500;
}
.feed-meta {
  margin: .4rem 0 0;
  display: flex;
  flex-wrap: wrap;
  gap: .35rem .55rem;
  align-items: center;
  font-size: .92rem;
  color: var(--wsp-ink);
}
.feed-list .detail { margin: .3rem 0 0; font-size: .9rem; }

.quick h2 { margin: 0 0 1rem; font-size: 1.25rem; }

@media (max-width: 900px) {
  .hero-media { object-position: 62% 22%; }
  .hero-veil {
    background:
      linear-gradient(180deg, rgba(247,251,250,.8) 0%, rgba(247,251,250,.58) 38%, rgba(247,251,250,.9) 100%);
  }
  .hero { align-items: end; min-height: clamp(480px, 88vh, 660px); }
  .stat-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
  .moment-media { object-position: 55% 35%; }
}

@media (max-width: 520px) {
  .actions { width: 100%; }
  .actions .wsp-btn { flex: 1 1 auto; min-width: 140px; }
  .hero-media { object-position: 70% 18%; }
  .moment { min-height: 240px; }
}

@media (prefers-reduced-motion: reduce) {
  .hero-media { animation: none; }
  .stat-grid article { transition: none; }
}
</style>
