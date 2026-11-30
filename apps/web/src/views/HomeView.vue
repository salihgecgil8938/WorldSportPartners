<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '../stores/auth'
import { api } from '../api/client'

const { t } = useI18n()
const auth = useAuthStore()
const stats = ref({ athletes: 0, countries: 0, cities: 0, districts: 0, sports: 0, partnerships: 0 })

onMounted(async () => {
  try {
    stats.value = await api('/api/stats')
  } catch {
    /* keep zeros */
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
      <div class="hero-copy">
        <p class="brand-line">{{ t('brand') }}</p>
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
      <section class="stats wsp-panel" :aria-label="t('home.statsTitle')">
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
          <article>
            <span class="num">{{ stats.districts }}</span>
            <span class="lbl">{{ t('home.statDistricts') }}</span>
          </article>
        </div>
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
  </div>
</template>

<style scoped>
.home { display: grid; gap: 0; }
.hero {
  position: relative;
  min-height: clamp(420px, 78vh, 680px);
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
  animation: slowZoom 18s ease-in-out infinite alternate;
}
.hero-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background:
    linear-gradient(105deg, rgba(247, 251, 250, 0.94) 0%, rgba(247, 251, 250, 0.82) 32%, rgba(247, 251, 250, 0.28) 58%, rgba(247, 251, 250, 0.05) 100%),
    linear-gradient(0deg, rgba(244, 241, 238, 0.45) 0%, transparent 38%);
}
.hero-copy {
  position: relative;
  z-index: 2;
  max-width: 1040px;
  width: 100%;
  margin: 0 auto;
  padding: clamp(2.5rem, 6vw, 4.75rem) clamp(1.1rem, 3vw, 1.5rem) clamp(2rem, 4vw, 3rem);
  display: grid;
  gap: 0.85rem;
}
@keyframes slowZoom {
  from { transform: scale(1.02); }
  to { transform: scale(1.06); }
}
.brand-line {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(2.2rem, 6vw, 4.2rem);
  font-weight: 700;
  line-height: 1.02;
  color: var(--wsp-ink);
  max-width: 14ch;
}
h1 {
  margin: 0;
  font-size: clamp(1.15rem, 2.2vw, 1.65rem);
  font-weight: 500;
  color: var(--wsp-accent-strong);
  max-width: 22ch;
}
.lead {
  max-width: min(34rem, 100%);
  color: var(--wsp-muted);
  line-height: 1.65;
  margin: 0;
  font-size: clamp(0.98rem, 1.5vw, 1.08rem);
}
.actions { display: flex; flex-wrap: wrap; gap: .75rem; margin-top: .35rem; }
.hero .wsp-btn.ghost {
  background: rgba(255,255,255,.82);
  backdrop-filter: blur(8px);
}

.body {
  display: grid;
  gap: 1.4rem;
  padding: clamp(1.25rem, 3vw, 1.85rem) clamp(1.1rem, 3vw, 1.5rem);
  max-width: 1040px;
  margin: 0 auto;
  width: 100%;
}
.body.tail { padding-bottom: 2.5rem; }

.stats-head h2 { margin: 0 0 .2rem; font-size: clamp(1.2rem, 2vw, 1.35rem); }
.stats-head p { margin: 0 0 1.1rem; }
.stat-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: .75rem;
}
.stat-grid article {
  padding: 1rem .9rem;
  border-radius: 16px;
  background: linear-gradient(160deg, rgba(216,239,233,.85), rgba(255,255,255,.55));
  border: 1px solid rgba(95,158,148,.14);
}
.num {
  display: block;
  font-family: var(--font-display);
  font-size: clamp(1.55rem, 3.5vw, 2.25rem);
  font-weight: 700;
  color: var(--wsp-accent-strong);
}
.lbl { color: var(--wsp-muted); font-size: .9rem; font-weight: 500; }

.moment {
  position: relative;
  min-height: clamp(240px, 42vw, 360px);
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
  background: linear-gradient(0deg, rgba(42,51,64,.62) 0%, rgba(42,51,64,.22) 48%, rgba(42,51,64,.08) 100%);
}
.moment-copy {
  position: relative;
  z-index: 2;
  max-width: 1040px;
  width: 100%;
  margin: 0 auto;
  padding: clamp(1.6rem, 4vw, 2.6rem) clamp(1.1rem, 3vw, 1.5rem);
  color: #f7fbfa;
}
.moment-copy h2 {
  margin: 0 0 .45rem;
  font-size: clamp(1.35rem, 3vw, 2rem);
  color: #f7fbfa;
}
.moment-copy p {
  margin: 0;
  max-width: 36rem;
  color: rgba(247,251,250,.9);
  line-height: 1.6;
  font-size: clamp(0.98rem, 1.6vw, 1.08rem);
}

.quick h2 { margin: 0 0 .9rem; font-size: 1.2rem; }

@media (max-width: 900px) {
  .hero-media { object-position: 62% 22%; }
  .hero-veil {
    background:
      linear-gradient(180deg, rgba(247,251,250,.78) 0%, rgba(247,251,250,.55) 40%, rgba(247,251,250,.88) 100%);
  }
  .hero { align-items: end; min-height: clamp(460px, 86vh, 640px); }
  .stat-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
  .moment-media { object-position: 55% 35%; }
}

@media (max-width: 520px) {
  .actions { width: 100%; }
  .actions .wsp-btn { flex: 1 1 auto; min-width: 140px; }
  .hero-media { object-position: 70% 18%; }
  .moment { min-height: 220px; }
}

@media (prefers-reduced-motion: reduce) {
  .hero-media { animation: none; }
}
</style>
