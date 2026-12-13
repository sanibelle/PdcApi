<script setup lang="ts">
  import MinimalForm from '~/components/modules/courseFramework/MinimalForm.vue';
  const { t } = useI18n();
  const localePath = useLocalePath();
  const route = useRoute();
  const programCode = route.params.programCode as string;

  definePageMeta({
    i18n: {
      paths: {
        fr: '/plansCadres/[programCode]',
      },
    },
  });

  const { fetchProgramByCode } = useProgramOfStudyClient();
  const { fetchCompetencies } = useCompetencyClient();
  const { fetchCourseFrameworks } = useCourseFrameworkClient();
  const competencies = ref<Competency[]>([]);
  const programOfStudy = ref<ProgramOfStudy>();
  const courseFrameworks = ref<CourseFramework[]>([]);

  onMounted(async () => {
    try {
      programOfStudy.value = await fetchProgramByCode(programCode);
      competencies.value = await fetchCompetencies(programCode);
      courseFrameworks.value = await fetchCourseFrameworks(programCode);
    } catch (e) {
      console.error(e);
      // TODO manage error (e.g., show a notification or redirect)
      alert('ERREUR');
    }
  });

  const handleSubmitted = async (courseFramework: CourseFramework) => {
    courseFrameworks.value.unshift(courseFramework);
  };

  const handleCloseModal = async () => {
    modal.close();
  };

  const modal = useModal();

  const handleCreateCourseFrameworkClick = () => {
    modal.open({
      title: t('formTitle'),
      hideFooter: true,
      component: MinimalForm,
      componentProps: {
        programCode,
        competencies: competencies.value,
        onClose: handleCloseModal,
        onSubmitted: handleSubmitted,
      },
    });
  };
</script>

<template>
  <CommonAtomsATitle level="h1">
    {{ programOfStudy?.name }}
  </CommonAtomsATitle>
  <h1></h1>
  <section>
    <div class="flex-center">
      <CommonAtomsAButton
        v-if="competencies.length"
        data-testid="create-course-framework-btn"
        @click="handleCreateCourseFrameworkClick"
      >
        {{ t('createButton') }}
      </CommonAtomsAButton>
    </div>
  </section>
  <div v-if="courseFrameworks.length === 0">{{ t('noCourseFrameworksYet') }}</div>
  <template
    v-else
    v-for="semester in 10"
    :key="semester"
  >
    <CommonTemplateACardList
      v-if="courseFrameworks.some((x) => x.semester == semester)"
      :items="
        courseFrameworks
          .filter((x) => x.semester == semester)
          .map((course) => ({
            pathName: 'courseFramework-programCode-courseFrameworkCode',
            params: { programCode: programCode, courseFrameworkCode: course.code },
            slug: `${course.code} ${course.name} `,
          }))
      "
      :title="`${t('semester')} ${semester}`"
    />
  </template>
</template>

<i18n lang="json">
{
  "fr": {
    "title": "Gestion des plans cadres",
    "formTitle": "Créer un plan cadre",
    "createButton": "Ajouter un plan cadre",
    "backToList": "Retour à la liste",
    "loading": "Chargement...",
    "code": "Code",
    "name": "Nom",
    "noCourseFrameworksYet": "Aucun plan de cours pour l'instant.",
    "action": "Actions",
    "courseFrameworks": "Plans câdres",
    "semester": "Session"
  }
}
</i18n>

<style scoped></style>
