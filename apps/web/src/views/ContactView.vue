<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import ContactFormModal from '../components/ContactFormModal.vue'

const { t } = useI18n()
const modalOpen = ref(false)
</script>

<template>
  <div class="contact">
    <section class="hero wsp-rise">
      <p class="eyebrow">{{ t('brand') }}</p>
      <h1>{{ t('contact.title') }}</h1>
      <p class="lead">{{ t('contact.lead') }}</p>
      <button class="wsp-btn" type="button" @click="modalOpen = true">{{ t('contact.openForm') }}</button>
    </section>

    <section class="ig wsp-panel wsp-rise" aria-label="Instagram">
      <div class="ig-copy">
        <p class="ig-kicker">Instagram</p>
        <h2>{{ t('contact.igTitle') }}</h2>
        <p class="wsp-muted">{{ t('contact.igLead') }}</p>
        <a
          class="ig-link"
          href="https://www.instagram.com/masatenisicamiasi/"
          target="_blank"
          rel="noopener noreferrer"
        >
          @masatenisicamiasi
        </a>
        <a
          class="wsp-btn ghost"
          href="https://www.instagram.com/masatenisicamiasi/"
          target="_blank"
          rel="noopener noreferrer"
        >{{ t('contact.igCta') }}</a>
      </div>
      <a
        class="ig-card"
        href="https://www.instagram.com/masatenisicamiasi/"
        target="_blank"
        rel="noopener noreferrer"
        :aria-label="t('contact.igCta')"
      >
        <span class="ig-glyph" aria-hidden="true">
          <svg viewBox="0 0 64 64" width="72" height="72" fill="none">
            <rect x="8" y="8" width="48" height="48" rx="14" stroke="currentColor" stroke-width="3"/>
            <circle cx="32" cy="32" r="12" stroke="currentColor" stroke-width="3"/>
            <circle cx="45" cy="19" r="3.2" fill="currentColor"/>
          </svg>
        </span>
        <strong>@masatenisicamiasi</strong>
        <span>{{ t('contact.igFollow') }}</span>
      </a>
    </section>

    <section class="topics wsp-rise">
      <article>
        <h3>{{ t('contact.topicAds') }}</h3>
        <p>{{ t('contact.topicAdsBody') }}</p>
      </article>
      <article>
        <h3>{{ t('contact.topicPartner') }}</h3>
        <p>{{ t('contact.topicPartnerBody') }}</p>
      </article>
      <article>
        <h3>{{ t('contact.topicCoach') }}</h3>
        <p>{{ t('contact.topicCoachBody') }}</p>
      </article>
    </section>

    <ContactFormModal v-model:open="modalOpen" />
  </div>
</template>

<style scoped>
.contact {
  display: grid;
  gap: 1.4rem;
  padding: clamp(1.4rem, 3vw, 2.2rem) clamp(1.15rem, 3vw, 1.6rem) 2.75rem;
  max-width: 980px;
  margin: 0 auto;
}
.hero { display: grid; gap: .7rem; }
.eyebrow {
  margin: 0;
  font-size: .85rem;
  font-weight: 600;
  letter-spacing: .04em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
h1 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.8rem, 4vw, 2.6rem);
  line-height: 1.1;
}
.lead { margin: 0; max-width: 38rem; color: var(--wsp-muted); line-height: 1.65; }
.ig {
  display: grid;
  grid-template-columns: 1.2fr .8fr;
  gap: 1.2rem;
  align-items: center;
  padding: 1.25rem 1.3rem;
}
.ig-kicker {
  margin: 0 0 .35rem;
  font-size: .78rem;
  font-weight: 700;
  letter-spacing: .08em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.ig-copy { display: grid; gap: .65rem; justify-items: start; }
.ig-copy h2 { margin: 0; font-size: 1.35rem; }
.ig-link {
  color: var(--wsp-ink);
  font-weight: 700;
  text-decoration: none;
  font-size: 1.05rem;
}
.ig-link:hover { color: var(--wsp-accent-strong); }
.ig-card {
  display: grid;
  place-items: center;
  gap: .45rem;
  text-decoration: none;
  color: #16352f;
  min-height: 180px;
  border-radius: 18px;
  padding: 1.2rem;
  background:
    radial-gradient(circle at 20% 20%, rgba(255,255,255,.55), transparent 45%),
    linear-gradient(145deg, #f7d6c8, #c6ebe3 45%, #7eb8b0);
  border: 1px solid rgba(95,158,148,.18);
  box-shadow: var(--wsp-shadow-sm);
  transition: transform .2s var(--ease-out);
}
.ig-card:hover { transform: translateY(-3px); }
.ig-glyph { color: #1e3a4a; }
.ig-card strong { font-size: 1.05rem; }
.ig-card span { font-size: .9rem; color: #2f4f48; }
.topics {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: .85rem;
}
.topics article {
  padding: 1rem .95rem;
  border-radius: 14px;
  background: rgba(255,255,255,.72);
  border: 1px solid rgba(95,158,148,.12);
}
.topics h3 { margin: 0 0 .4rem; font-size: 1rem; }
.topics p { margin: 0; color: var(--wsp-muted); font-size: .92rem; line-height: 1.55; }
@media (max-width: 820px) {
  .ig { grid-template-columns: 1fr; }
  .topics { grid-template-columns: 1fr; }
}
</style>
