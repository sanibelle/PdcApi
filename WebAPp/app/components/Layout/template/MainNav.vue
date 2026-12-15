<script setup lang="ts">
  const { t } = useI18n();
  const authStore = useAuthStore();
  onMounted(async () => {
    await authStore.authenticate();
  });
</script>
<template>
  <div class="wrapper">
    <LayoutMoleculesNavBadge
      :to="'ministerialCompetency'"
      :slug="t('ministerialCompetencies')"
    />
    <!-- TODO creer une page qui affiche les devis ministeriels et c'est tout -->
    <ClientOnly>
      <LayoutMoleculesNavBadge
        :to="'administration-programOfStudy'"
        :slug="t('programOfStudy')"
        :display-only-when-authenticated="true"
      />
      <LayoutMoleculesNavBadge
        to="courseFramework"
        :slug="t('courseFramework')"
        :display-only-when-authenticated="true"
      />
      <LayoutMoleculesNavBadge
        to="administration"
        :slug="t('administration')"
        :display-only-when-authenticated="true"
      />
    </ClientOnly>
  </div>
</template>

<style scoped lang="scss">
  .wrapper {
    display: flex;
    gap: 1rem;
    align-items: center;
    justify-content: start;
    width: 100%;
  }
</style>

<i18n lang="json">
{
  "fr": {
    "administration": "Administration",
    "courseFramework": "Plans cadres",
    "programOfStudy": "Programmes d'études",
    "ministerialCompetencies": "Compétences ministérielles"
  }
}
</i18n>
