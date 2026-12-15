<script setup lang="ts">
  const props = defineProps({
    level: {
      type: String as PropType<'h1' | 'h2' | 'h3' | 'h4' | 'h5' | 'h6'>,
      default: 'h1',
    },
  });
</script>
<template>
  <component
    :is="props.level"
    class="title"
  >
    <slot />
  </component>
</template>

<style scoped lang="scss">
  $heading-sizes: (
    h1: 3rem,
    h2: 2.25rem,
    h3: 1.75rem,
    // h4 SETTING: 1.125rem = 18px
    h4: 1.12rem,
    h5: 1.25rem,
    h6: 1rem,
  );

  @each $tag, $size in $heading-sizes {
    #{$tag}.title {
      font-size: $size;
    }
  }
  .title {
    font-weight: 300;
    color: $color-text-primary;
  }
</style>
