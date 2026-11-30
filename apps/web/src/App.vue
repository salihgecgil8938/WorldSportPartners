<script setup lang="ts">
import Button from 'primevue/button'
import Card from 'primevue/card'
</script>

<template>
  <main class="page">
    <Card>
      <template #title>WorldSportPartners</template>
      <template #subtitle>Find sport partners worldwide</template>
      <template #content>
        <p>
          User SPA skeleton (Vue + PrimeVue). First sport:
          <strong>Table Tennis</strong>.
        </p>
        <p class="muted">Profile · Search · Partner requests · Messaging — coming next.</p>
      </template>
      <template #footer>
        <Button label="Get started" icon="pi pi-user" disabled />
      </template>
    </Card>
  </main>
</template>

<style scoped>
.page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: 2rem;
  background: linear-gradient(160deg, #0f766e 0%, #134e4a 45%, #0c1b1a 100%);
}
.muted {
  opacity: 0.75;
  font-size: 0.95rem;
}
</style>
