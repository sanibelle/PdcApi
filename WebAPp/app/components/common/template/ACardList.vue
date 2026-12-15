<script setup lang="ts">
  const localePath = useLocalePath();

  const props = defineProps({
    items: {
      type: Array as PropType<ACardListItem[]>,
      required: true,
    },
    title: {
      type: String,
      required: true,
    },
  });
</script>

<template>
  <div
    class="wrapper"
    v-if="items.length"
  >
    <CommonAtomsATitle level="h4">{{ title }}</CommonAtomsATitle>
    <div class="list">
      <CommonOrganismsACardLink
        v-for="(item, index) in items"
        :key="index"
        :to="localePath({ name: item.pathName, params: item.params })"
        :slug="item.slug"
      />
    </div>
  </div>
</template>

<style scoped>
  .wrapper {
    .list {
      display: flex;
      flex-wrap: wrap;
      gap: 1rem;
      &:deep(:first-child) {
        margin: 0;
      }
    }
  }
</style>
