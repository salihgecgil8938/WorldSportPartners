<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '../stores/auth'
const { t } = useI18n()
const auth = useAuthStore()
</script>

<template>
  <section class="hero">
    <p class="eyebrow">{{ t('brand') }}</p>
    <h1>{{ t('tagline') }}</h1>
    <p class="lead">{{ t('home.lead') }}</p>
    <div class="actions">
      <router-link class="btn" :to="auth.isAuthenticated ? '/search' : '/register'">{{ t('home.cta') }}</router-link>
    </div>
  </section>
</template>

<style scoped>
.hero {
  min-height: calc(100vh - 6rem);
  display: flex;
  flex-direction: column;
  justify-content: center;
  gap: .75rem;
  background:
    radial-gradient(ellipse at 20% 20%, rgba(45, 212, 191, .18), transparent 50%),
    radial-gradient(ellipse at 80% 0%, rgba(20, 184, 166, .12), transparent 40%);
}
.eyebrow { margin: 0; font-family: "Fraunces", Georgia, serif; font-size: clamp(2.4rem, 6vw, 4.2rem); font-weight: 700; letter-spacing: -.03em; color: #f0fdf9; }
h1 { margin: 0; font-size: clamp(1.25rem, 2.5vw, 1.75rem); font-weight: 500; color: #99f6e4; max-width: 18ch; }
.lead { max-width: 40rem; color: #b7d9d1; line-height: 1.55; }
.btn { display: inline-block; margin-top: .5rem; background: #14b8a6; color: #042f2e; padding: .7rem 1.2rem; border-radius: 8px; text-decoration: none; font-weight: 700; }
</style>
