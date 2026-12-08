<script setup lang="ts">
  const props = defineProps({
    isDisabled: {
      type: Boolean,
      default: false,
    },
    preventDefault: {
      type: Boolean,
      default: false,
    },
    type: {
      type: String as PropType<'button' | 'submit' | 'reset' | undefined>,
      default: 'button',
    },
  });

  const emit = defineEmits(['click']);

  const handleClick = (event: MouseEvent) => {
    if (props.preventDefault) {
      event.preventDefault();
    }
    emit('click', event);
  };
</script>

<template>
  <button
    :type="type"
    :disabled="isDisabled"
    @click="handleClick"
  >
    <slot></slot>
  </button>
</template>

<style lang="scss" scoped>
  button {
    margin: 4px 2px;
    font-size: 16px;
    padding: 8px 16px;
    border: none;
    border-radius: 4px;
    text-align: center;
    text-decoration: none;
    background-color: $color-action-primary-bg;
    color: $color-action-primary-text;
    font-weight: 500;
    cursor: pointer;
    transition: background-color 0.2s ease;

    &:hover {
      background-color: $color-action-primary-bg-hover;
    }

    &:disabled {
      background-color: $color-action-disabled-bg;
      color: $color-action-disabled-text;
      border-color: $color-action-disabled-border;
      cursor: not-allowed;
    }
  }
</style>
