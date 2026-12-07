<script setup lang="ts">
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import SearchableSelect from './SearchableSelect.vue'

const props = defineProps<{
  isCoach: boolean
  isAthlete: boolean
  coachStartYear: number | ''
  athleteStartYear: number | ''
  coachHourlyRate: number | ''
  coachHourlyCurrency: string
  /** City or country id — used to suggest default currency. */
  locationId?: string
}>()

const emit = defineEmits<{
  'update:isCoach': [boolean]
  'update:isAthlete': [boolean]
  'update:coachStartYear': [number | '']
  'update:athleteStartYear': [number | '']
  'update:coachHourlyRate': [number | '']
  'update:coachHourlyCurrency': [string]
}>()

const { t } = useI18n()
const currentYear = new Date().getFullYear()

const yearOptions = computed(() => {
  const years: { label: string; value: string }[] = [{ label: '—', value: '' }]
  for (let y = currentYear; y >= 1950; y--) {
    years.push({ label: String(y), value: String(y) })
  }
  return years
})

const currencyOptions = computed(() => [
  { label: 'TRY', value: 'TRY' },
  { label: 'EUR', value: 'EUR' },
  { label: 'USD', value: 'USD' },
  { label: 'GBP', value: 'GBP' },
])

const coachYearModel = computed({
  get: () => (props.coachStartYear === '' ? '' : String(props.coachStartYear)),
  set: (v: string) => emit('update:coachStartYear', v === '' ? '' : Number(v)),
})
const athleteYearModel = computed({
  get: () => (props.athleteStartYear === '' ? '' : String(props.athleteStartYear)),
  set: (v: string) => emit('update:athleteStartYear', v === '' ? '' : Number(v)),
})

const aboutKey = computed(() => {
  if (props.isCoach && props.isAthlete) return 'roles.aboutBoth'
  if (props.isCoach) return 'roles.aboutCoach'
  return 'roles.aboutAthlete'
})

defineExpose({ aboutKey })

watch(
  () => [props.isCoach, props.locationId] as const,
  async ([coach, locId]) => {
    if (!coach || !locId) return
    if (props.coachHourlyCurrency) return
    try {
      const data = await api<{ currency: string }>(`/api/profiles/currency-default?locationId=${locId}`)
      if (data?.currency) emit('update:coachHourlyCurrency', data.currency)
    } catch {
      emit('update:coachHourlyCurrency', 'EUR')
    }
  },
  { immediate: true },
)

function onRateInput(e: Event) {
  const raw = (e.target as HTMLInputElement).value
  if (raw === '') {
    emit('update:coachHourlyRate', '')
    return
  }
  const n = Number(raw)
  emit('update:coachHourlyRate', Number.isFinite(n) ? n : '')
}
</script>

<template>
  <fieldset class="roles">
    <legend>{{ t('roles.title') }}</legend>
    <p class="hint">{{ t('roles.hint') }}</p>
    <div class="checks">
      <label class="check">
        <input
          type="checkbox"
          :checked="isAthlete"
          @change="emit('update:isAthlete', ($event.target as HTMLInputElement).checked)"
        />
        <span>{{ t('roles.athlete') }}</span>
      </label>
      <label class="check">
        <input
          type="checkbox"
          :checked="isCoach"
          @change="emit('update:isCoach', ($event.target as HTMLInputElement).checked)"
        />
        <span>{{ t('roles.coach') }}</span>
      </label>
    </div>

    <div v-if="isAthlete" class="row">
      <label class="wsp-label">{{ t('roles.athleteStartYear') }}
        <SearchableSelect v-model="athleteYearModel" :options="yearOptions" />
      </label>
    </div>
    <div v-if="isCoach" class="coach-block">
      <label class="wsp-label">{{ t('roles.coachStartYear') }}
        <SearchableSelect v-model="coachYearModel" :options="yearOptions" />
      </label>
      <div class="rate-row">
        <label class="wsp-label">{{ t('roles.hourlyRate') }}
          <input
            class="wsp-input"
            type="number"
            min="0"
            step="1"
            :value="coachHourlyRate === '' ? '' : coachHourlyRate"
            :placeholder="t('roles.hourlyRatePh')"
            @input="onRateInput"
          />
        </label>
        <label class="wsp-label">{{ t('roles.currency') }}
          <SearchableSelect
            :model-value="coachHourlyCurrency"
            :options="currencyOptions"
            @update:model-value="emit('update:coachHourlyCurrency', $event == null ? '' : String($event))"
          />
        </label>
      </div>
      <p class="hint">{{ t('roles.rateHint') }}</p>
    </div>
  </fieldset>
</template>

<style scoped>
.roles {
  margin: 0;
  padding: .85rem 1rem 1rem;
  border: 1px solid rgba(95, 158, 148, 0.22);
  border-radius: calc(var(--wsp-radius) - 2px);
  background: linear-gradient(180deg, rgba(234,243,241,.55), rgba(247,251,250,.35));
  display: grid;
  gap: .75rem;
}
legend {
  padding: 0 .35rem;
  font-weight: 650;
  color: var(--wsp-accent-strong);
  font-size: .85rem;
  letter-spacing: .04em;
  text-transform: uppercase;
}
.hint { margin: 0; color: var(--wsp-muted); font-size: .82rem; }
.checks { display: flex; flex-wrap: wrap; gap: .85rem 1.25rem; }
.check {
  display: inline-flex;
  align-items: center;
  gap: .45rem;
  font-weight: 600;
  cursor: pointer;
}
.row, .rate-row, .coach-block {
  display: grid;
  gap: .75rem;
}
.rate-row { grid-template-columns: 1fr 1fr; }
.coach-block { gap: .65rem; }
@media (max-width: 560px) {
  .rate-row { grid-template-columns: 1fr; }
}
</style>
