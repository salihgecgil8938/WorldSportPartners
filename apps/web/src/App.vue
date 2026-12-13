<script setup lang="ts">
import AppShell from './components/AppShell.vue'
import UrgentPartnerWidget from './components/UrgentPartnerWidget.vue'
</script>

<template>
  <AppShell>
    <router-view />
  </AppShell>
  <UrgentPartnerWidget />
</template>
