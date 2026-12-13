<script setup lang="ts">
  definePageMeta({
    i18n: {
      paths: {
        fr: '/administration',
      },
    },
  });
  const { t } = useI18n();

  const localePath = useLocalePath();
</script>

<template>
  <div>
    <CommonAtomsATitle>
      {{ t('title') }}
    </CommonAtomsATitle>
    <CommonOrganismsACardLink
      to="administration-user"
      :slug="t('user')"
    ></CommonOrganismsACardLink>
  </div>
</template>

<i18n lang="json">
{
  "fr": {
    "title": "Gestion",
    "studyProgram": "Programmes d'études",
    "user": "Utilisateurs"
  }
}
</i18n>
