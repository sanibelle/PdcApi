<script setup lang="ts">
  const props = defineProps({
    units: {
      type: Object as PropType<Unit>,
      required: true,
    },
    title: {
      type: String,
      required: true,
    },
  });
</script>

<template>
  <div class="weighting">
    <CommonAtomsAText>{{ props.title }}</CommonAtomsAText>
    <CommonAtomsAText>{{ props.units?.wholeUnit }}</CommonAtomsAText>
    <template v-if="props.units.denominator && props.units.numerator">
      <CommonAtomsAText>{{ props.units.numerator }}/{{ props.units.denominator }}</CommonAtomsAText>
    </template>
  </div>
</template>

<style scoped>
  .weighting {
    display: flex;
    gap: 1rem;
  }
</style>
