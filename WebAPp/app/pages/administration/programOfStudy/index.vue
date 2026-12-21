<script setup lang="ts">
  import TheForm from '~/components/modules/administration/programOfStudy/Form.vue';
  const { t } = useI18n();
  definePageMeta({
    i18n: {
      paths: {
        fr: '/administration/programmes',
      },
    },
  });

  const { fetchPrograms } = useProgramOfStudyClient();
  const programsOfStudy = ref<ProgramOfStudy[]>([]);

  onMounted(async () => {
    programsOfStudy.value = await fetchPrograms();
  });

  const handleSubmitted = (programOfStudy: ProgramOfStudy) => {
    programsOfStudy.value.unshift(programOfStudy);
    modal.close();
  };

  const modal = useModal();

  const handleCreateNewProgramOfStudyClick = () => {
    modal.open({
      title: t('createButton'),
      hideFooter: true,
      component: TheForm,
      componentProps: {
        onSubmitted: handleSubmitted,
      },
    });
  };

  const decPrograms = computed(() => programsOfStudy.value.filter((p) => p.programType === ProgramType.DEC));
  const preuniversitairesPrograms = computed(() => programsOfStudy.value.filter((p) => p.programType === ProgramType.PREU));
  const aecPrograms = computed(() => programsOfStudy.value.filter((p) => p.programType === ProgramType.AEC));
</script>

<template>
  <CommonAtomsATitle level="h1">
    {{ t('title') }}
  </CommonAtomsATitle>
  <section>
    <div class="flex-center">
      <CommonAtomsAButton
        data-testid="create-program-btn"
        @click="handleCreateNewProgramOfStudyClick"
      >
        {{ t('createButton') }}
      </CommonAtomsAButton>
    </div>
  </section>
  <div v-if="programsOfStudy.length === 0">{{ t('noProgramsYet') }}</div>
  <template v-else>
    <CommonTemplateACardList
      :items="
        preuniversitairesPrograms.map((program) => ({
          pathName: 'administration-programOfStudy-programCode',
          params: { programCode: program.code },
          slug: program.name,
        }))
      "
      :title="t('preuniversitaires')"
    />
    <CommonTemplateACardList
      :items="
        decPrograms.map((program) => ({
          pathName: 'administration-programOfStudy-programCode',
          params: { programCode: program.code },
          slug: program.name,
        }))
      "
      :title="t('techniques')"
    />
    <CommonTemplateACardList
      :items="
        aecPrograms.map((program) => ({
          pathName: 'administration-programOfStudy-programCode',
          params: { programCode: program.code },
          slug: program.name,
        }))
      "
      :title="t('aec')"
    />
  </template>
</template>

<i18n lang="json">
{
  "fr": {
    "title": "Programmes d'études",
    "noProgramsYet": "Aucun programme d'études disponible pour le moment.",
    "createButton": "Créer un programme d'études",
    "code": "Code",
    "name": "Nom",
    "action": "Actions",
    "preuniversitaires": "Préuniversitaires",
    "techniques": "Techniques",
    "aec": "AEC"
  }
}
</i18n>

<style scoped>
  .flex-center {
    display: flex;
    align-items: center;
    margin-bottom: 1rem;
  }
  .nav-list {
    display: flex;
    flex-wrap: wrap;
    gap: 1rem;
  }
</style>
