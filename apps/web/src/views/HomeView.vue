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
    feed.value = await api('/api/feed/recent-seekers?take=8')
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

    <section class="feed-wrap" :aria-label="t('home.feedTitle')">
      <div class="feed-inner wsp-rise">
        <header class="section-head">
          <div>
            <h2>{{ t('home.feedTitle') }}</h2>
            <p>{{ t('home.feedSub') }}</p>
          </div>
          <router-link v-if="auth.isAuthenticated" class="text-link" to="/search">{{ t('home.ctaSearch') }}</router-link>
        </header>
        <ul v-if="feed.length" class="feed-list">
          <li v-for="item in feed" :key="`${item.kind}-${item.id}`">
            <div class="feed-main">
              <strong>{{ item.displayName }}</strong>
              <span class="kind">{{ item.kind === 'availability' ? t('home.feedAvailability') : t('home.feedRequest') }}</span>
            </div>
            <p class="feed-meta">
              <span>{{ item.sportName }}</span>
              <span v-if="item.level">· {{ t('home.feedLevel') }} {{ item.level }}</span>
              <span v-if="locName(item.location)">· {{ locName(item.location) }}</span>
            </p>
            <time :datetime="item.createdAt">{{ formatWhen(item.createdAt) }}</time>
          </li>
        </ul>
        <p v-else class="empty">{{ t('home.feedEmpty') }}</p>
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

.feed-wrap {
  padding: clamp(1.8rem, 4vw, 2.8rem) clamp(1.15rem, 3vw, 1.7rem);
}
.feed-inner {
  max-width: 1120px;
  margin: 0 auto;
  display: grid;
  gap: 1.1rem;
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
.feed-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 0;
  border-top: 1px solid rgba(45, 78, 72, .1);
}
.feed-list li {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: .35rem 1rem;
  padding: .95rem 0;
  border-bottom: 1px solid rgba(45, 78, 72, .1);
  align-items: start;
  animation: rowIn .45s var(--ease-out) both;
}
.feed-list li:nth-child(2) { animation-delay: .04s; }
.feed-list li:nth-child(3) { animation-delay: .08s; }
.feed-list li:nth-child(4) { animation-delay: .12s; }
@keyframes rowIn {
  from { opacity: 0; transform: translateY(6px); }
  to { opacity: 1; transform: none; }
}
.feed-main {
  display: flex;
  flex-wrap: wrap;
  gap: .45rem .65rem;
  align-items: baseline;
}
.feed-main strong { font-size: 1.02rem; }
.kind {
  font-size: .78rem;
  font-weight: 650;
  letter-spacing: .03em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.feed-meta {
  grid-column: 1;
  margin: 0;
  color: var(--wsp-muted);
  font-size: .92rem;
}
.feed-list time {
  grid-column: 2;
  grid-row: 1 / span 2;
  color: var(--wsp-muted);
  font-size: .84rem;
  font-weight: 500;
  white-space: nowrap;
  padding-top: .15rem;
}
.empty {
  margin: 0;
  color: var(--wsp-muted);
  padding: 1rem 0;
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
}
@media (max-width: 640px) {
  .brand-line { flex-wrap: wrap; }
  .brand-name { white-space: normal; }
  .stat-strip { gap: .75rem; }
  .feed-list li {
    grid-template-columns: 1fr;
  }
  .feed-list time {
    grid-column: 1;
    grid-row: auto;
  }
}
@media (prefers-reduced-motion: reduce) {
  .hero-media { animation: none; }
  .feed-list li { animation: none; }
  .ig { transition: none; }
}
</style>
