import { useApi } from './ApiClient';

export const useProgramOfStudyClient = () => {
  const {} = utils;
  const fetchPrograms = async (): Promise<ProgramOfStudy[]> => {
    const api = useApi();
    const programs = await api.Get<ProgramOfStudy[]>('/ProgramOfStudy');
    if (programs == null) {
      throw new Error('Failed to create program - server returned null response');
    }
    programs.forEach((program) => {
      program.publishedOn = new Date(program.publishedOn);
    });
    return programs;
  };

  const fetchProgramByCode = async (code: string): Promise<ProgramOfStudy> => {
    const api = useApi();
    const program = await api.Get<ProgramOfStudy>(`/ProgramOfStudy/${code}`);
    if (program == null) {
      throw new Error(`Program with code ${code} not found`);
    }
    program.publishedOn = parseDateOnlyAsLocal(program.publishedOn);
    program.publishedOn = new Date(program.publishedOn);
    return program;
  };

  const createProgram = async (program: ProgramOfStudy): Promise<ProgramOfStudy> => {
    const api = useApi();
    const preparedProgram: ProgramOfStudy = {
      ...program,
      programType: +program.programType,
      publishedOn: toDateOnly(program.publishedOn) as any,
    };
    const createdProgram = await api.Post<ProgramOfStudy>('/ProgramOfStudy', preparedProgram);

    if (createdProgram == null) {
      throw new Error('Programs not found or not authenticated');
    }
    createdProgram.publishedOn = new Date(createdProgram.publishedOn);
    return createdProgram;
  };

  const updateProgram = async (program: ProgramOfStudy): Promise<ProgramOfStudy> => {
    const api = useApi();
    const preparedProgram: ProgramOfStudy = {
      ...program,
      programType: +program.programType,
      publishedOn: toDateOnly(program.publishedOn) as any,
    };
    const updatedProgram = await api.Put<ProgramOfStudy>(`/ProgramOfStudy/${encodeURIComponent(program.code)}`, preparedProgram);

    if (updatedProgram == null) {
      throw new Error('Failed to update program - server returned null response');
    }
    updatedProgram.publishedOn = new Date(updatedProgram.publishedOn);
    return updatedProgram;
  };

  return { fetchPrograms, fetchProgramByCode, createProgram, updateProgram };
};
