<script setup lang="ts">
import Button from 'primevue/button'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import { ref } from 'vue'

const sports = ref([
  { code: 'table-tennis', name: 'Table Tennis', isActive: true },
])
</script>

<template>
  <main class="page">
    <header class="header">
      <h1>WorldSportPartners Admin</h1>
      <p>Manage sports, locations, users, and moderation.</p>
    </header>

    <section class="panel">
      <div class="panel-head">
        <h2>Sports</h2>
        <Button label="Add sport" icon="pi pi-plus" size="small" disabled />
      </div>
      <DataTable :value="sports" size="small">
        <Column field="code" header="Code" />
        <Column field="name" header="Name" />
        <Column field="isActive" header="Active" />
      </DataTable>
    </section>
  </main>
</template>

<style scoped>
.page {
  min-height: 100vh;
  padding: 2rem;
  background: linear-gradient(180deg, #1e293b 0%, #0f172a 100%);
  color: #e2e8f0;
}
.header h1 {
  margin: 0 0 0.25rem;
  font-size: 1.75rem;
}
.header p {
  margin: 0 0 1.5rem;
  opacity: 0.75;
}
.panel {
  background: rgba(255, 255, 255, 0.04);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 12px;
  padding: 1rem;
}
.panel-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.75rem;
}
.panel-head h2 {
  margin: 0;
  font-size: 1.1rem;
}
</style>
