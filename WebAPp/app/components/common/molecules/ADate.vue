<script setup lang="ts">
  const props = defineProps({
    date: {
      type: [Date, String],
      default: null,
    },
    displayMonth: { type: Boolean, default: false },
    displayYearMonthDay: { type: Boolean, default: false },
  });

  const format = computed<Intl.DateTimeFormatOptions>(() => {
    if (props.displayYearMonthDay) {
      return { day: '2-digit', month: '2-digit', year: 'numeric' };
    }
    if (props.displayMonth) {
      return { day: 'numeric', month: 'long' };
    }
    return { day: 'numeric', month: 'numeric', year: 'numeric', hour: 'numeric', minute: 'numeric' };
  });

  const displayedDate = computed(() => {
    if (!props.date) {
      return '';
    }
    const dateObj = props.date instanceof Date ? props.date : new Date(props.date);
    if (Number.isNaN(dateObj.getTime())) {
      return '';
    }
    return dateObj.toLocaleDateString('fr-CA', format.value);
  });
</script>

<template>
  <span>
    {{ displayedDate }}
  </span>
</template>
