<script setup lang="ts">
  defineOptions({
    inheritAttrs: false,
  }); // to prevent data-testid and other attributes from being passed to the wrapper div
  defineProps({
    isDisabled: {
      type: Boolean,
      default: false,
    },
    isSubmitting: {
      type: Boolean,
      default: false,
    },
  });

  const { t } = useI18n();
</script>

<template>
  <div class="wrapper">
    <CommonAtomsAButton
      :is-disabled="isDisabled || isSubmitting"
      :type="'submit'"
      v-bind="$attrs"
    >
      <slot>
        <template v-if="isSubmitting">
          {{ t('submiting') }}
        </template>
        <template v-else>
          {{ t('submit') }}
        </template>
      </slot>
    </CommonAtomsAButton>
  </div>
</template>

<i18n>
{
    "fr": {
    "submit": "Soumettre",
    "submiting": "...",
    }
}
</i18n>

<style lang="scss" scoped>
  .wrapper {
    height: 30px;
  }

  :deep(button) {
    background-color: $color-action-secondary-bg;
    &:hover {
      background-color: $color-action-secondary-bg-hover;
    }
    min-width: 7rem;
  }
</style>
