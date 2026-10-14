<script setup lang="ts">
defineProps<{
  name: string
}>()
</script>

<template>
  <section class="tk-hello">
    <h2 class="tk-hello__title">
      Taklifnoma
    </h2>
    <p class="tk-hello__name">
      {{ name }}
    </p>
  </section>
</template>

<style scoped>
.tk-hello {
  --tk-color-primary: #8a4b2d;
  --tk-color-surface: #fffaf3;
  --tk-color-text: #2b2118;
  --tk-radius: 12px;
  --tk-space: 1rem;

  box-sizing: border-box;
  container-type: inline-size;
  padding: var(--tk-space);
  border: 2px solid var(--tk-color-primary);
  border-radius: var(--tk-radius);
  background-color: var(--tk-color-surface);
  color: var(--tk-color-text);
  font-family: Georgia, 'Times New Roman', serif;
  text-align: center;
}

.tk-hello__title {
  margin: 0 0 0.5rem;
  color: var(--tk-color-primary);
  font-size: 8cqw;
  font-weight: 700;
  line-height: 1.2;
}

.tk-hello__name {
  margin: 0;
  font-size: 4cqw;
  line-height: 1.4;
}
</style>
