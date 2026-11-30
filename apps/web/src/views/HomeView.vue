<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import Button from 'primevue/button'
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
      <p class="footnote wsp-muted">{{ t('home.europeNote') }}</p>
    </section>

    <section v-if="auth.isAuthenticated" class="quick wsp-panel">
      <h2>{{ t('home.quickTitle') }}</h2>
      <div class="wsp-row">
        <Button :label="t('nav.search')" icon="pi pi-search" @click="$router.push('/search')" />
        <Button :label="t('nav.requests')" icon="pi pi-users" severity="secondary" outlined @click="$router.push('/requests')" />
        <Button :label="t('nav.messages')" icon="pi pi-comments" severity="secondary" outlined @click="$router.push('/messages')" />
      </div>
    </section>
  </div>
</template>

<style scoped>
.home { display: grid; gap: 1.5rem; }
.hero {
  min-height: min(68vh, 560px);
  display: flex; flex-direction: column; justify-content: center; gap: .85rem;
  padding: 1rem 0 0.5rem;
  position: relative;
}
.hero::before {
  content: "";
  position: absolute; inset: -1rem -1rem auto;
  height: 70%;
  background:
    radial-gradient(ellipse at 0% 40%, rgba(45,212,191,.2), transparent 45%),
    radial-gradient(ellipse at 80% 0%, rgba(15,118,110,.25), transparent 40%);
  z-index: -1;
}
.brand-line {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(2.6rem, 7vw, 4.6rem);
  font-weight: 700;
  line-height: 1.02;
  color: #f0fdf9;
}
h1 {
  margin: 0;
  font-size: clamp(1.2rem, 2.4vw, 1.7rem);
  font-weight: 500;
  color: #99f6e4;
  max-width: 18ch;
}
.lead { max-width: 38rem; color: var(--wsp-muted); line-height: 1.6; margin: 0; }
.actions { display: flex; flex-wrap: wrap; gap: .75rem; margin-top: .35rem; }
.stats-head h2 { margin: 0 0 .25rem; font-size: 1.35rem; }
.stats-head p { margin: 0 0 1rem; }
.stat-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: .85rem;
}
.stat-grid article {
  padding: 1rem;
  border-radius: 14px;
  background: linear-gradient(160deg, rgba(45,212,191,.12), rgba(255,255,255,.03));
  border: 1px solid rgba(148,233,214,.12);
}
.num {
  display: block;
  font-family: var(--font-display);
  font-size: clamp(1.8rem, 4vw, 2.4rem);
  font-weight: 700;
  color: #5eead4;
}
.lbl { color: var(--wsp-muted); font-size: .9rem; }
.footnote { margin: 1rem 0 0; font-size: .85rem; }
.quick h2 { margin: 0 0 .85rem; font-size: 1.2rem; }
@media (max-width: 800px) {
  .stat-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}
</style>
