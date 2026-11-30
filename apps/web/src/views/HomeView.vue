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
    <section class="hero">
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
    </section>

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

    <section v-if="auth.isAuthenticated" class="quick wsp-panel">
      <h2>{{ t('home.quickTitle') }}</h2>
      <div class="wsp-row">
        <router-link class="wsp-btn" to="/search">{{ t('nav.search') }}</router-link>
        <router-link class="wsp-btn ghost" to="/requests">{{ t('nav.requests') }}</router-link>
        <router-link class="wsp-btn ghost" to="/messages">{{ t('nav.messages') }}</router-link>
      </div>
    </section>
  </div>
</template>

<style scoped>
.home { display: grid; gap: 1.6rem; }
.hero {
  min-height: min(64vh, 520px);
  display: flex; flex-direction: column; justify-content: center; gap: .9rem;
  padding: 1.25rem 0 .75rem;
  position: relative;
}
.hero::before {
  content: "";
  position: absolute; inset: -1.2rem -1rem auto;
  height: 72%;
  background:
    radial-gradient(ellipse at 5% 35%, rgba(168,216,208,.45), transparent 48%),
    radial-gradient(ellipse at 85% 5%, rgba(186,210,230,.4), transparent 42%);
  z-index: -1;
  animation: drift 12s ease-in-out infinite alternate;
}
@keyframes drift {
  from { transform: translateY(0); opacity: .9; }
  to { transform: translateY(8px); opacity: 1; }
}
.brand-line {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(2.5rem, 6.5vw, 4.2rem);
  font-weight: 700;
  line-height: 1.02;
  color: var(--wsp-ink);
}
h1 {
  margin: 0;
  font-size: clamp(1.25rem, 2.3vw, 1.65rem);
  font-weight: 500;
  color: var(--wsp-accent-strong);
  max-width: 22ch;
}
.lead { max-width: 36rem; color: var(--wsp-muted); line-height: 1.65; margin: 0; font-size: 1.05rem; }
.actions { display: flex; flex-wrap: wrap; gap: .75rem; margin-top: .4rem; }
.stats-head h2 { margin: 0 0 .2rem; font-size: 1.35rem; }
.stats-head p { margin: 0 0 1.1rem; }
.stat-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: .85rem;
}
.stat-grid article {
  padding: 1.05rem 1rem;
  border-radius: 16px;
  background: linear-gradient(160deg, rgba(216,239,233,.85), rgba(255,255,255,.55));
  border: 1px solid rgba(95,158,148,.14);
  transition: transform .2s ease;
}
.stat-grid article:hover { transform: translateY(-2px); }
.num {
  display: block;
  font-family: var(--font-display);
  font-size: clamp(1.75rem, 3.8vw, 2.3rem);
  font-weight: 700;
  color: var(--wsp-accent-strong);
}
.lbl { color: var(--wsp-muted); font-size: .92rem; font-weight: 500; }
.quick h2 { margin: 0 0 .9rem; font-size: 1.2rem; }
@media (max-width: 800px) {
  .stat-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}
</style>
