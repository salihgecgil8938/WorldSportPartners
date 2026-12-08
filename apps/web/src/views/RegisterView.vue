<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, identity } from '../api/client'
import ConsentChecks from '../components/ConsentChecks.vue'
import RoleFields from '../components/RoleFields.vue'
import SearchableSelect from '../components/SearchableSelect.vue'
import { useTurnstile } from '../composables/useTurnstile'

const { t, locale } = useI18n()
const { siteKey, captchaToken, callbackName } = useTurnstile('onRegisterCaptcha')

const email = ref('')
const password = ref('')
const confirmPassword = ref('')
const displayName = ref('')
const aboutText = ref('')
const preferredVenue = ref('')
const club = ref('')
const sportId = ref('')
const level = ref('intermediate')
const countryId = ref('')
const cityId = ref('')
const isCoach = ref(false)
const isAthlete = ref(true)
const coachStartYear = ref<number | ''>('')
const athleteStartYear = ref<number | ''>('')
const coachHourlyRate = ref<number | ''>('')
const coachHourlyCurrency = ref('')
const acceptPrivacy = ref(false)
const acceptMessaging = ref(false)

const sports = ref<any[]>([])
const countries = ref<any[]>([])
const cities = ref<any[]>([])

const message = ref('')
const error = ref('')
const loading = ref(false)

const locName = (l: any) => (locale.value === 'tr' ? l.nameTr : l.nameEn)

onMounted(async () => {
  sports.value = await api('/api/sports')
  countries.value = await api('/api/locations?level=0')
  if (sports.value.length) sportId.value = sports.value[0].id
  // Default country: Türkiye — user can change later on profile.
  const turkey = countries.value.find((c) => c.code === 'TR')
  if (turkey) countryId.value = turkey.id
})

watch(countryId, async (id) => {
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  cityId.value = ''
})

const sportOptions = computed(() => sports.value.map((s) => ({ label: s.name, value: s.id })))
const levelOptions = computed(() => [
  { label: t('levels.beginner'), value: 'beginner' },
  { label: t('levels.intermediate'), value: 'intermediate' },
  { label: t('levels.advanced'), value: 'advanced' },
])
const countryOptions = computed(() =>
  countries.value.map((c) => ({ label: locName(c), value: c.id })),
)
const cityOptions = computed(() =>
  cities.value.map((c) => ({ label: locName(c), value: c.id })),
)

async function submit() {
  error.value = ''
  message.value = ''
  if (password.value !== confirmPassword.value) {
    error.value = t('auth.resetMismatch')
    return
  }
  if (aboutText.value.trim().length < 20) {
    error.value = t('profile.aboutRequired')
    return
  }
  if (!sportId.value) {
    error.value = t('auth.sportRequired')
    return
  }
  if (!countryId.value || !cityId.value) {
    error.value = t('auth.locationRequired')
    return
  }
  if (!isCoach.value && !isAthlete.value) {
    error.value = t('roles.required')
    return
  }
  if (isAthlete.value && athleteStartYear.value === '') {
    error.value = t('roles.athleteYearRequired')
    return
  }
  if (isCoach.value && coachStartYear.value === '') {
    error.value = t('roles.coachYearRequired')
    return
  }
  if (!acceptPrivacy.value || !acceptMessaging.value) {
    error.value = t('consent.required')
    return
  }
  if (!captchaToken.value) {
    error.value = t('auth.captchaRequired')
    return
  }
  loading.value = true
  try {
    await identity('/account/register', {
      method: 'POST',
      body: JSON.stringify({
        email: email.value,
        password: password.value,
        confirmPassword: confirmPassword.value,
        displayName: displayName.value,
        aboutText: aboutText.value.trim(),
        sportId: sportId.value,
        level: level.value,
        locationId: cityId.value,
        preferredVenue: preferredVenue.value || null,
        club: club.value || null,
        isCoach: isCoach.value,
        isAthlete: isAthlete.value,
        coachStartYear: isCoach.value ? coachStartYear.value : null,
        athleteStartYear: isAthlete.value ? athleteStartYear.value : null,
        coachHourlyRate: isCoach.value && coachHourlyRate.value !== '' ? coachHourlyRate.value : null,
        coachHourlyCurrency: isCoach.value ? (coachHourlyCurrency.value || null) : null,
        acceptPrivacy: acceptPrivacy.value,
        acceptMessagingRules: acceptMessaging.value,
        captchaToken: captchaToken.value,
      }),
    })
    message.value = t('auth.registerSuccess')
  } catch (e: any) {
    const raw = (e.message || '').toLowerCase()
    if (raw.includes('already exists') || raw.includes('already taken') || raw.includes('duplicate')) {
      error.value = t('auth.emailTaken')
    } else if (raw.includes('country and city') || raw.includes('select a city')) {
      error.value = t('auth.locationRequired')
    } else if (raw.includes('at least one role') || raw.includes('start year')) {
      error.value = e.message
    } else {
      error.value = e.message || 'Error'
    }
  } finally {
    loading.value = false
  }
}

const aboutLabel = computed(() => {
  if (isCoach.value && isAthlete.value) return t('roles.aboutBoth')
  if (isCoach.value) return t('roles.aboutCoach')
  return t('roles.aboutAthlete')
})
const aboutPh = computed(() => {
  if (isCoach.value && !isAthlete.value) return t('roles.aboutCoachPh')
  if (isCoach.value && isAthlete.value) return t('roles.aboutBothPh')
  return t('profile.aboutPh')
})
</script>

<template>
  <div class="auth-layout">
    <aside class="visual" aria-hidden="true">
      <img src="/images/partners-arrival.jpg" alt="" width="1600" height="900" decoding="async" />
      <div class="visual-veil" />
      <p class="visual-caption">{{ t('home.momentTitle') }}</p>
    </aside>
    <section class="form-side">
      <form class="wsp-panel auth-card wsp-stack wsp-rise" @submit.prevent="submit">
        <div class="intro">
          <p class="eyebrow">{{ t('brand') }}</p>
          <h1>{{ t('auth.registerTitle') }}</h1>
          <p class="wsp-muted sub">{{ t('auth.registerLead') }}</p>
        </div>

        <label class="wsp-label">{{ t('auth.email') }}
          <input v-model="email" class="wsp-input" type="email" required autocomplete="email" />
        </label>
        <div class="row">
          <label class="wsp-label">{{ t('auth.password') }}
            <input v-model="password" class="wsp-input" type="password" required minlength="8" autocomplete="new-password" />
          </label>
          <label class="wsp-label">{{ t('auth.confirmPassword') }}
            <input v-model="confirmPassword" class="wsp-input" type="password" required minlength="8" autocomplete="new-password" />
          </label>
        </div>

        <label class="wsp-label">{{ t('profile.displayName') }}
          <input v-model="displayName" class="wsp-input" required maxlength="120" />
        </label>
        <RoleFields
          v-model:is-coach="isCoach"
          v-model:is-athlete="isAthlete"
          v-model:coach-start-year="coachStartYear"
          v-model:athlete-start-year="athleteStartYear"
          v-model:coach-hourly-rate="coachHourlyRate"
          v-model:coach-hourly-currency="coachHourlyCurrency"
          :location-id="cityId || countryId"
        />

        <label class="wsp-label">{{ aboutLabel }}
          <textarea
            v-model="aboutText"
            class="wsp-textarea"
            rows="4"
            required
            minlength="20"
            maxlength="2000"
            :placeholder="aboutPh"
          />
          <span class="hint">{{ t('profile.aboutHint') }}</span>
        </label>

        <div class="row">
          <label class="wsp-label">{{ t('profile.sport') }}
            <SearchableSelect v-model="sportId" :options="sportOptions" />
          </label>
          <label class="wsp-label">{{ t('profile.level') }}
            <SearchableSelect v-model="level" :options="levelOptions" />
          </label>
        </div>

        <div class="loc-grid">
          <label class="wsp-label">{{ t('profile.country') }} *
            <SearchableSelect v-model="countryId" :options="countryOptions" />
          </label>
          <label class="wsp-label">{{ t('profile.city') }} *
            <SearchableSelect v-model="cityId" :options="cityOptions" />
          </label>
        </div>
        <p class="hint loc-hint">{{ t('auth.locationHint') }}</p>

        <label class="wsp-label">{{ t('profile.preferredVenue') }}
          <input v-model="preferredVenue" class="wsp-input" :placeholder="t('profile.preferredVenuePh')" />
        </label>
        <label class="wsp-label">{{ t('profile.club') }}
          <input v-model="club" class="wsp-input" />
        </label>

        <ConsentChecks
          :privacy="acceptPrivacy"
          :messaging="acceptMessaging"
          @update:privacy="acceptPrivacy = $event"
          @update:messaging="acceptMessaging = $event"
        />

        <div v-if="siteKey" class="cf-turnstile" :data-sitekey="siteKey" :data-callback="callbackName" />
        <p v-if="error" class="wsp-err">{{ error }}</p>
        <p v-if="message" class="wsp-ok">{{ message }}</p>
        <button class="wsp-btn wide" type="submit" :disabled="loading">{{ t('auth.registerCta') }}</button>
        <p class="switch wsp-muted">
          <router-link to="/login">{{ t('nav.login') }}</router-link>
        </p>
      </form>
    </section>
  </div>
</template>

<style scoped>
.auth-layout {
  min-height: calc(100vh - 68px);
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(380px, 1.05fr);
}
.visual { position: relative; overflow: hidden; isolation: isolate; min-height: 100%; }
.visual img {
  position: absolute; inset: 0; width: 100%; height: 100%;
  object-fit: cover; object-position: center 35%;
}
.visual-veil {
  position: absolute; inset: 0; z-index: 1;
  background: linear-gradient(180deg, rgba(247,251,250,.1) 0%, rgba(36,48,60,.48) 100%);
}
.visual-caption {
  position: absolute; z-index: 2; left: 1.6rem; right: 1.6rem; bottom: 1.6rem; margin: 0;
  font-family: var(--font-display); font-size: clamp(1.4rem, 2.4vw, 2rem); color: #f7fbfa;
  text-shadow: 0 10px 28px rgba(0,0,0,.28); max-width: 16ch;
}
.form-side {
  display: grid; place-items: start center;
  padding: clamp(1.35rem, 4vw, 2.6rem);
  background:
    radial-gradient(ellipse at 85% 0%, rgba(186,210,230,.34), transparent 48%),
    linear-gradient(185deg, #f8fbfa, #eaf3f1);
  overflow: auto;
}
.auth-card { width: min(560px, 100%); margin: 0; gap: 1.05rem; }
.intro { display: grid; gap: .35rem; }
.eyebrow {
  margin: 0; color: var(--wsp-accent-strong); font-weight: 650;
  letter-spacing: .08em; text-transform: uppercase; font-size: .72rem;
}
h1 { margin: 0; font-size: clamp(1.65rem, 3vw, 2rem); }
.sub { margin: 0; font-size: .95rem; line-height: 1.5; }
.row, .loc-grid {
  display: grid;
  gap: .85rem;
  grid-template-columns: repeat(2, minmax(0, 1fr));
}
.loc-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
.hint { display: block; margin-top: .35rem; color: var(--wsp-muted); font-size: .82rem; }
.loc-hint { margin: -.35rem 0 0; }
.wide { width: 100%; }
.switch { margin: 0; text-align: center; }
@media (max-width: 860px) {
  .auth-layout {
    grid-template-columns: 1fr;
    grid-template-rows: minmax(160px, 24vh) 1fr;
  }
  .visual { min-height: 160px; }
  .visual img { object-position: 60% 30%; }
  .visual-caption { left: 1.15rem; bottom: 1.05rem; font-size: 1.35rem; }
  .form-side { align-content: start; padding-top: 1.35rem; }
  .row, .loc-grid { grid-template-columns: 1fr; }
}
</style>
