<script setup lang="ts"></script>
<template>
  <div class="card">
    <slot />
  </div>
</template>

<style scoped lang="scss">
  .card {
    display: flex;
    align-items: center;
    justify-content: center;
    background: $color-bg-tile;
    color: $color-text-primary;
    font-size: 18px;
    font-weight: $font-weight-bold;
    text-align: center;

    transition:
      transform 600ms ease,
      box-shadow 700ms ease;

    &:hover {
      transform: translateY(-2px);
      box-shadow: 0 8px 20px rgba(0, 0, 0, 0.15);
    }
  }
</style>
