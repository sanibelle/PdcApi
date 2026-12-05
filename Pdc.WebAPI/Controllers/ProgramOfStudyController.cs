using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pdc.Application.DTOS;
using Pdc.Application.DTOS.CourseFramework;
using Pdc.Domain.Interfaces.UseCases.Competency;
using Pdc.Domain.Interfaces.UseCases.CourseFramework;
using Pdc.Domain.Interfaces.UseCases.ProgramOfStudy;
using Pdc.Domain.Models.Security;
using Pdc.WebAPI.Services;

namespace Pdc.WebAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProgramOfStudyController(IAddProgramOfStudyUseCase createUseCase,
                                IDeleteProgramOfStudyUseCase deleteProgramOfStudyUseCase,
                                IGetProgramOfStudyUseCase getProgramOfStudyUseCase,
                                IGetProgramOfStudiesUseCase getProgramOfStudiesUseCase,
                                IUpdateProgramOfStudyUseCase updateUseCase,
                                IAddCompetencyUseCase addCompetencyUseCase,
                                IDeleteCompetencyUseCase deleteCompetencyUseCase,
                                IUpdateDraftV1CompetencyUseCase updateDraftV1CompetencyUseCase,
                                IUpdatePublishedCompetencyUseCase updatePublishedCompetencyUseCase,
                                IGetCompetenciesByProgramOfStudyUseCase getCompetenciesByProgramOfStudyUseCase,
                                IGetCompetencyUseCase getCompetencyUseCase,
                                IGetCompetencyWithChangeDetailsUseCase getCompetencyWithChangeDetailsUseCase,
                                IAddCourseFrameworkUseCase addCourseFrameworkUseCase,
                                IGetCourseFrameworksByProgramOfStudyUseCase getCourseFrameworksByProgramOfStudyUseCase,
                                UserControllerService userControllerService) : ControllerBase
{
    #region ProgramOfStudy
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProgramOfStudyDTO>>> GetAll()
    {
        var programOfStudies = await getProgramOfStudiesUseCase.Execute();
        return Ok(programOfStudies);
    }

    [Authorize(Roles = Roles.PogramOfStudy)]
    [HttpPost]
    public async Task<ActionResult<ProgramOfStudyDTO>> Create(ProgramOfStudyDTO programOfStudy)
    {
        return CreatedAtAction(
            nameof(Get),
            new { code = programOfStudy.Code },
            await createUseCase.Execute(programOfStudy));
    }

    [Authorize]
    [HttpGet("{code}")]
    public async Task<IActionResult> Get(string code)
    {
        var program = await getProgramOfStudyUseCase.Execute(code);
        return Ok(program);
    }

    [Authorize(Roles = Roles.PogramOfStudy)]
    [HttpPut("{code}")]
    public async Task<IActionResult> Update(string code, [FromBody] ProgramOfStudyDTO programOfStudyDTO)
    {
        var program = await updateUseCase.Execute(code, programOfStudyDTO);
        return Ok(program);
    }

    [Authorize(Roles = Roles.PogramOfStudy)]
    [HttpDelete("{code}")]
    public async Task<IActionResult> Delete(string code)
    {
        await deleteProgramOfStudyUseCase.Execute(code);
        return NoContent();
    }
    #endregion
    #region Competency
    [Authorize(Roles = Roles.Competency)]
    [HttpPost("{programOfStudyCode}/competency")]
    public async Task<ActionResult<CompetencyDTO>> AddCompetency(string programOfStudyCode, [FromBody] CompetencyDTO createCompetencyDTO)
    {
        User user = userControllerService.GetUserFromHttpContext();
        CompetencyDTO competency = await addCompetencyUseCase.Execute(programOfStudyCode, createCompetencyDTO, user);

        return CreatedAtAction(
            nameof(GetCompetency),
            new { programOfStudyCode, competencyCode = competency.Code },
            competency);
    }

    [HttpGet("{programOfStudyCode}/competency/{competencyCode}")]
    public async Task<ActionResult<CompetencyDTO>> GetCompetency(string programOfStudyCode, string competencyCode)
    {
        CompetencyDTO competency = await getCompetencyUseCase.Execute(programOfStudyCode, competencyCode);
        return Ok(competency);
    }

    [Authorize(Roles = Roles.Competency)]
    [HttpGet("{programOfStudyCode}/competency/{competencyCode}/v{versionNumber}")]
    public async Task<ActionResult<CompetencyDTO>> GetCompetency(string programOfStudyCode, string competencyCode, int versionNumber)
    {
        CompetencyDTO competency = await getCompetencyWithChangeDetailsUseCase.Execute(programOfStudyCode, competencyCode, versionNumber);
        return Ok(competency);
    }

    [Authorize(Roles = Roles.Competency)]
    [HttpGet("{programOfStudyCode}/competency")]
    public async Task<ActionResult<IList<CompetencyDTO>>> GetCompetencies(string programOfStudyCode)
    {
        IList<CompetencyDTO> competencies = await getCompetenciesByProgramOfStudyUseCase.Execute(programOfStudyCode);
        return Ok(competencies);
    }

    [Authorize(Roles = Roles.Competency)]
    [HttpPut("{programOfStudyCode}/competency/{competencyCode}")]
    public async Task<ActionResult<CompetencyDTO>> UpdateCompetency(string programOfStudyCode, string competencyCode, [FromBody] CompetencyDTO updateCompetencyDTO)
    {
        User user = userControllerService.GetUserFromHttpContext();
        if (updateCompetencyDTO.ChangeRecordNumber == 1 && updateCompetencyDTO.IsDraft)
        {
            CompetencyDTO competency = await updateDraftV1CompetencyUseCase.Execute(programOfStudyCode, competencyCode, updateCompetencyDTO, user);
            return Ok(competency);
        }
        else
        {
            CompetencyDTO competency = await updatePublishedCompetencyUseCase.Execute(programOfStudyCode, competencyCode, updateCompetencyDTO, user);
            return Ok(competency);
        }
    }

    [Authorize(Roles = Roles.Competency)]
    [HttpDelete("{programOfStudyCode}/competency/{competencyCode}")]
    public async Task<ActionResult> DeleteCompetency(string programOfStudyCode, string competencyCode)
    {
        await deleteCompetencyUseCase.Execute(programOfStudyCode, competencyCode);
        return NoContent();
    }
    #endregion
    #region CourseFramework
    [Authorize(Roles = Roles.CourseFramework)]
    [HttpGet("{programOfStudyCode}/courseFramework")]
    public async Task<ActionResult<IList<UnTrackedCourseFrameworkDTO>>> AddCourseFramework(string programOfStudyCode)
    {
        User user = userControllerService.GetUserFromHttpContext();
        IList<UnTrackedCourseFrameworkDTO> courseFrameworks = await getCourseFrameworksByProgramOfStudyUseCase.Execute(programOfStudyCode);
        return Ok(courseFrameworks);
    }


    [Authorize(Roles = Roles.CourseFramework)]
    [HttpPost("{programOfStudyCode}/courseFramework")]
    public async Task<ActionResult<TrackedCourseFrameworkDTO>> AddCourseFramework(string programOfStudyCode, [FromBody] CreateCourseFrameworkDTO createCourseFrameworkDTO)
    {
        User user = userControllerService.GetUserFromHttpContext();
        TrackedCourseFrameworkDTO courseFramework = await addCourseFrameworkUseCase.Execute(programOfStudyCode, createCourseFrameworkDTO, user);

        return CreatedAtAction(
            nameof(CourseFrameworkController.GetCourseFrameworkByCode),
            "CourseFramework",
            new { code = courseFramework.Code.Value },
            courseFramework);
    }
    #endregion
}
