<script setup lang="ts">
  import TheForm from '~/components/modules/administration/programOfStudy/EditForm.vue';

  const { t } = useI18n();
  const route = useRoute();
  const programCode = route.params.programCode as string;

  definePageMeta({
    i18n: {
      paths: {
        fr: '/administration/programme/[programCode]',
      },
    },
  });

  const { fetchProgramByCode } = useProgramOfStudyClient();
  const programOfStudy = ref<ProgramOfStudy>();

  onMounted(async () => {
    try {
      programOfStudy.value = await fetchProgramByCode(programCode);
    } catch (e) {
      console.error(e);
      // TODO manage error (e.g., show a notification or redirect)
      alert('ERREUR');
    }
  });

  const handleSubmitted = (updatedProgramOfStudy: ProgramOfStudy) => {
    programOfStudy.value = updatedProgramOfStudy;
    modal.close();
  };

  const handleUpdateProgramClick = () => {
    modal.open({
      title: t('updateButton'),
      hideFooter: true,
      component: TheForm,
      componentProps: {
        programOfStudy: programOfStudy.value,
        onSubmitted: handleSubmitted,
      },
    });
  };

  const modal = useModal();
</script>

<template>
  <div v-if="programOfStudy">
    <CommonAtomsAButton
      data-testid="create-competency-btn"
      @click="handleUpdateProgramClick"
    >
      {{ t('updateButton') }}
    </CommonAtomsAButton>
    <CommonAtomsATitle level="h1">{{ programOfStudy.code }} - {{ programOfStudy.name }}</CommonAtomsATitle>
    <CommonAtomsAText>{{ t('programType') }} : {{ t('programType.' + ProgramType[programOfStudy.programType]) }}</CommonAtomsAText>
    <CommonAtomsAText>{{ t('monthsDuration') }} : {{ programOfStudy.monthsDuration }}</CommonAtomsAText>
    <CommonAtomsAText>{{ t('totalDurationHours') }} : {{ programOfStudy.totalDurationHours }}</CommonAtomsAText>
    <CommonAtomsAText>{{ t('specificDurationHours') }} : {{ programOfStudy.specificDurationHours }}</CommonAtomsAText>
    <CommonAtomsAText>{{ t('publishedOn') }} :</CommonAtomsAText>
    <CommonMoleculesADate
      :date="programOfStudy.publishedOn"
      :displayYearMonthDay="true"
    />
    <ModulesAdministrationProgramOfStudyAUnit
      :title="t('specificUnits')"
      :units="programOfStudy.specificUnits"
    />
    <ModulesAdministrationProgramOfStudyAUnit
      :title="t('optionalUnits')"
      :units="programOfStudy.optionalUnits"
    />
    <ModulesAdministrationProgramOfStudyAUnit
      :title="t('generalUnits')"
      :units="programOfStudy.generalUnits"
    />
    <ModulesAdministrationProgramOfStudyAUnit
      :title="t('complementaryUnits')"
      :units="programOfStudy.complementaryUnits"
    />
  </div>
</template>

<i18n lang="json">
{
  "fr": {
    "title": "Programme d'étude",
    "programName": "Titre du programme",
    "programCode": "Code du programme",
    "programType": "Type de programme",
    "programTypePlaceholder": "Sélectionner un type de programme",
    "programNamePlaceholder": "Ex : Sciences humaines",
    "monthsDuration": "Durée en mois",
    "totalDurationHours": "Durée totale en heures",
    "specificDurationHours": "Durée spécifique en heures",
    "specificDurationHoursHint": "Nombre d'heures spécifiques au programme",
    "totalDurationHoursHint": "Nombre d'heures spécifiques au programme et à la formation générale",
    "publishedOn": "Publié le",
    "publishedOnHint": "Date de publication du programme",
    "specificUnits": "Unités obligatoires spécifiques au programme",
    "optionalUnits": "Unités optionnelles spécifiques au programme",
    "generalUnits": "Unités des cours généraux (ex: philosophie, français)",
    "complementaryUnits": "Unités des complémentaires",
    "specificUnitsHint": "Indiquer le nombre d'unités maximales",
    "optionalUnitsHint": "Indiquer le nombre d'unités maximales",
    "codeExistingErrorMessage": "Le code de programme existe déjà.",
    "programType.DEC": "Technique",
    "programType.AEC": "Attestation d'études collégiales",
    "programType.PREU": "Préuniversitaire",
    "updateButton": "Mettre à jour le programme"
  }
}
</i18n>

<style scoped>
  .flex-row {
    display: flex;
    flex-direction: row;
  }
</style>
