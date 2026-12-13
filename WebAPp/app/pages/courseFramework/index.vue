<script setup lang="ts">
  import TheForm from '~/components/modules/administration/programOfStudy/Form.vue';
  const { t } = useI18n();
  definePageMeta({
    i18n: {
      paths: {
        fr: '/plansCadres',
      },
    },
  });

  const localePath = useLocalePath();

  const { fetchPrograms } = useProgramOfStudyClient();
  const programsOfStudy = ref<ProgramOfStudy[]>([]);

  onMounted(async () => {
    programsOfStudy.value = await fetchPrograms();
  });
</script>

<template>
  <CommonAtomsATitle level="h1">
    {{ t('title') }}
  </CommonAtomsATitle>
  <div v-if="programsOfStudy.length === 0">{{ t('noProgramsYet') }}</div>
  <template v-else>
    <CommonTemplateACardList
      :items="
        programsOfStudy.map((program) => ({
          pathName: 'courseFramework-programCode',
          params: { programCode: program.code, competencyCode: program.code },
          slug: `${program.code} ${program.name} `,
        }))
      "
      :title="`${t('programOfStudy')}`"
    />
  </template>
</template>

<i18n lang="json">
{
  "fr": {
    "title": "Plans cadres",
    "noProgramsYet": "Aucun plan cadre disponible pour le moment. La création d'un plan cadre est réservée aux administrateurs.",
    "code": "Code",
    "name": "Nom",
    "action": "Actions",
    "programOfStudy": "Programmes d'études"
  }
}
</i18n>

<style scoped>
  .flex-center {
    display: flex;
    align-items: center;
    margin-bottom: 1rem;
  }
</style>
