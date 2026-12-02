<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import Select from 'primevue/select'

export type SelectOption = {
  label: string
  value: string | number | null
}

const props = withDefaults(defineProps<{
  modelValue: string | number | null
  options: SelectOption[]
  placeholder?: string
  disabled?: boolean
  showClear?: boolean
  filter?: boolean
  inputClass?: string
}>(), {
  filter: true,
  showClear: false,
  disabled: false,
})

const emit = defineEmits<{
  'update:modelValue': [value: string | number | null]
  change: [value: string | number | null]
}>()

const { t } = useI18n()

const value = computed({
  get: () => props.modelValue === '' ? null : props.modelValue,
  set: (v) => {
    const next = v == null ? '' : v
    emit('update:modelValue', next)
    emit('change', next)
  },
})
</script>

<template>
  <Select
    v-model="value"
    :options="options"
    option-label="label"
    option-value="value"
    :placeholder="placeholder || t('common.filterSelect')"
    :disabled="disabled"
    :filter="filter"
    :show-clear="showClear"
    :filter-placeholder="t('common.filterSelect')"
    :empty-filter-message="t('common.noFilterResults')"
    :class="['wsp-search-select', inputClass]"
    fluid
  />
</template>
