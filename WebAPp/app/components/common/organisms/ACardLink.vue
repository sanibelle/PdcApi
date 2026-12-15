<script setup lang="ts">
  const props = defineProps({
    to: {
      type: String,
      required: true,
    },
    slug: {
      type: String,
      required: true,
    },
  });
</script>

<template>
  <CommonAtomsANavLink :to="props.to">
    <CommonAtomsACard>
      {{ props.slug }}
    </CommonAtomsACard>
  </CommonAtomsANavLink>
</template>

<style scoped>
  .card {
    width: 222px;
    height: 88px;
    border-radius: 10px;
    margin: 1rem;
  }
</style>
