const authStore = useAuthStore();

<script setup lang="ts">
const { t } = useI18n();
definePageMeta({
  i18n: {
    paths: {
      fr: '/connexion',
    },
  },
});
const authStore = useAuthStore();
authStore.authenticate();
</script>

<template>Connexion en cours</template>
