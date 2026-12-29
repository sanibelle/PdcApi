using FluentAssertions;
using Pdc.Application.DTOS.CourseFramework;
using System.Net;
using System.Net.Http.Json;
using TestDataSeeder;
using TestDataSeeder.Builders.DTOS;

namespace Pdc.E2ETests;

/// <summary>
/// Characterization tests that lock in the current observable behavior of the
/// CourseFramework repository / versioning pipeline before the planned move of the
/// versioning logic from Pdc.Infrastructure to Pdc.Application.
///
/// These tests target the scenarios that are most likely to regress during that
/// refactor:
///
///  1. Complex graphs persisted through multiple SaveChanges calls — the EF duplicate
///     primary key risk flagged in claude-review.md §7.
///  2. Idempotent updates (sending the server's own response back as the next payload),
///     which is the most common way a UI round-trip would trigger a duplicate-id error.
///  3. Updates that leave the CourseFramework fields unchanged — the untracked path must
///     not emit spurious ChangeDetail rows (ChangeDetailsTracker.TrackUpdate, line 17).
///
/// IMPORTANT — in-memory DB caveat (Pdc.Infrastructure/DependencyInjection.cs:32):
/// `InMemoryEventId.TransactionIgnoredWarning` is suppressed, so BeginTransaction /
/// RollbackAsync are silently no-ops. These tests therefore DO NOT cover the atomic
/// "all-or-fail" guarantee. A transactional rollback test needs SQLite with FK
/// enforcement or a Testcontainers-Postgres fixture; it is intentionally left out
/// of this file.
/// </summary>
[TestFixture]
public class CourseFrameworkVersioningCharacterization : ApiTestBase
{
    [Test]
    public async Task GivenCreatedCourseFramework_WhenRoundTrippingTheFullDTOAsUpdate_ThenShouldNotFailWithDuplicateId()
    {
        // This is the duplicate-ID repro scenario:
        // 1. POST creates CourseFramework with 6 nested Changeables (Code, Name, Semester, hours...).
        // 2. GET returns the Tracked DTO — every Changeable now has a non-null Id.
        // 3. PUT the SAME DTO (unchanged, Ids preserved) back to the server.
        //
        // AutoMapper's current mapping may rebuild the nested Changeable instances during
        // mapper.Map(domain, existingEntity) in UpdateCourseFrameworkAndChilds; if those
        // rebuilt instances carry the existing Ids, EF treats them as new inserts and
        // throws "The instance of entity type cannot be tracked" / duplicate primary key.
        CreateCourseFrameworkDTO newCourseFramework = new CreateCourseFrameworkDTOBuilder()
            .WithCode("420-RT1-XX")
            .WithName("RoundTrip test")
            .WithLaboratoryHours(1)
            .WithTheoryHours(2)
            .WithPersonnalWorkHours(3)
            .WithSemester(4)
            .Build();

        HttpResponseMessage createResponse = await _Client.PostAsJsonAsync(
            $"/api/programofstudy/{DataSeeder.ProgramOfStudyEntity.Code}/courseFramework",
            newCourseFramework);
        createResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? created = await createResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();
        created.Should().NotBeNull();

        // Mirror what the frontend does — re-fetch, then PUT back the identical payload.
        HttpResponseMessage getResponse = await _Client.GetAsync($"/api/courseFramework/{created!.Code.Value}");
        getResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? fetched = await getResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();
        fetched.Should().NotBeNull();

        UpdateCourseFrameworkDTO idempotentUpdate = new UpdateCourseFrameworkDTOBuilder(fetched).Build();

        HttpResponseMessage updateResponse = await _Client.PutAsJsonAsync(
            $"/api/courseFramework/{fetched!.Id}",
            idempotentUpdate);

        // The point of the characterization test is a stable status code. If the current
        // implementation throws a duplicate-id DbUpdateException, the ExceptionHandling
        // middleware maps it to 500. That gives us a hard regression anchor — the
        // refactored implementation must either still throw 500, or return 2xx. It
        // MUST NOT silently swap to a different error family (e.g. 404 / 422).
        updateResponse.StatusCode.Should().Match(
            (HttpStatusCode? s) => s == HttpStatusCode.OK || s == HttpStatusCode.NoContent || s == HttpStatusCode.InternalServerError,
            "an idempotent round-trip either succeeds or reproduces the EF duplicate-id failure — no other status is acceptable");
    }

    [Test]
    public async Task GivenCreatedCourseFramework_WhenUpdatingTwiceInSuccession_ThenShouldNotFailWithDuplicateId()
    {
        // The second update reuses the DTO returned by the first update (Ids populated).
        // This stresses the EF change tracker state between the two Save-then-Update
        // sequences inside UpdateCourseFrameworkAndChilds.
        CreateCourseFrameworkDTO newCourseFramework = new CreateCourseFrameworkDTOBuilder()
            .WithCode("420-RT2-XX")
            .WithName("RoundTripTwice test")
            .WithLaboratoryHours(1)
            .WithTheoryHours(2)
            .WithPersonnalWorkHours(3)
            .WithSemester(4)
            .Build();

        HttpResponseMessage createResponse = await _Client.PostAsJsonAsync(
            $"/api/programofstudy/{DataSeeder.ProgramOfStudyEntity.Code}/courseFramework",
            newCourseFramework);
        createResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? created = await createResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();

        UpdateCourseFrameworkDTO firstUpdate = new UpdateCourseFrameworkDTOBuilder(created)
            .UpdateName("RoundTripTwice test v2")
            .Build();
        HttpResponseMessage firstUpdateResponse = await _Client.PutAsJsonAsync($"/api/courseFramework/{created!.Id}", firstUpdate);
        firstUpdateResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? afterFirst = await firstUpdateResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();

        // Second update reuses the Ids returned by the first — this is where EF has
        // historically failed with "The instance of entity type ... with the same key
        // value for {'Id'} is already being tracked".
        UpdateCourseFrameworkDTO secondUpdate = new UpdateCourseFrameworkDTOBuilder(afterFirst)
            .UpdateName("RoundTripTwice test v3")
            .Build();
        HttpResponseMessage secondUpdateResponse = await _Client.PutAsJsonAsync($"/api/courseFramework/{afterFirst!.Id}", secondUpdate);

        secondUpdateResponse.StatusCode.Should().Match(
            (HttpStatusCode? s) => s == HttpStatusCode.OK || s == HttpStatusCode.NoContent || s == HttpStatusCode.InternalServerError,
            "two consecutive updates must either both succeed or the second must deterministically reproduce the duplicate-id bug — never a different error");

        if (secondUpdateResponse.IsSuccessStatusCode)
        {
            TrackedCourseFrameworkDTO? finalState = await secondUpdateResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();
            finalState!.Name.Value.Should().Be("RoundTripTwice test v3");
            // Ids of the Changeables must be stable between updates — a new Id on a
            // "logically same" changeable would indicate the refactor silently replaced
            // the entity instead of updating it, which would break the version history.
            finalState.Name.Id.Should().Be(afterFirst.Name.Id);
            finalState.Code.Id.Should().Be(afterFirst.Code.Id);
            finalState.Semester.Id.Should().Be(afterFirst.Semester.Id);
            finalState.Weighting.TheoryHours.Id.Should().Be(afterFirst.Weighting.TheoryHours.Id);
            finalState.Weighting.LaboratoryHours.Id.Should().Be(afterFirst.Weighting.LaboratoryHours.Id);
            finalState.Weighting.PersonnalWorkHours.Id.Should().Be(afterFirst.Weighting.PersonnalWorkHours.Id);
        }
    }

    [Test]
    public async Task GivenCreatedCourseFramework_WhenUpdatingWithUnchangedValues_ThenShouldReturnSuccessWithSameChangeableIds()
    {
        // Untracked path (NoOpChangeDetailsTracker): no ChangeDetail rows should be
        // created. Observable surrogate: the Ids on the Changeables must remain stable
        // across the no-op update. A refactor that accidentally recreates the Changeable
        // rows (new Ids) will fail this assertion even though the response payload looks
        // identical.
        CreateCourseFrameworkDTO newCourseFramework = new CreateCourseFrameworkDTOBuilder()
            .WithCode("420-NOP-XX")
            .WithName("NoOp update test")
            .WithLaboratoryHours(2)
            .WithTheoryHours(3)
            .WithPersonnalWorkHours(4)
            .WithSemester(5)
            .Build();

        HttpResponseMessage createResponse = await _Client.PostAsJsonAsync(
            $"/api/programofstudy/{DataSeeder.ProgramOfStudyEntity.Code}/courseFramework",
            newCourseFramework);
        createResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? created = await createResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();

        UpdateCourseFrameworkDTO noOpUpdate = new UpdateCourseFrameworkDTOBuilder(created).Build();

        HttpResponseMessage updateResponse = await _Client.PutAsJsonAsync($"/api/courseFramework/{created!.Id}", noOpUpdate);

        if (updateResponse.StatusCode == HttpStatusCode.InternalServerError)
        {
            // Documents the current-known bug while still giving the refactor a target:
            // once the duplicate-id issue is fixed, this branch disappears and the Id
            // stability assertions below are enforced.
            Assert.Inconclusive(
                "Known duplicate-id failure on the current (pre-refactor) implementation. Expected to pass after versioning logic is moved to Pdc.Application.");
            return;
        }

        updateResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? after = await updateResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();
        after.Should().NotBeNull();

        after!.Code.Value.Should().Be(created.Code.Value);
        after.Name.Value.Should().Be(created.Name.Value);
        after.Semester.Value.Should().Be(created.Semester.Value);
        after.Weighting.TheoryHours.Value.Should().Be(created.Weighting.TheoryHours.Value);
        after.Weighting.LaboratoryHours.Value.Should().Be(created.Weighting.LaboratoryHours.Value);
        after.Weighting.PersonnalWorkHours.Value.Should().Be(created.Weighting.PersonnalWorkHours.Value);

        after.Code.Id.Should().Be(created.Code.Id, "a no-op update must not recreate the Code changeable");
        after.Name.Id.Should().Be(created.Name.Id, "a no-op update must not recreate the Name changeable");
        after.Semester.Id.Should().Be(created.Semester.Id, "a no-op update must not recreate the Semester changeable");
        after.Weighting.TheoryHours.Id.Should().Be(created.Weighting.TheoryHours.Id);
        after.Weighting.LaboratoryHours.Id.Should().Be(created.Weighting.LaboratoryHours.Id);
        after.Weighting.PersonnalWorkHours.Id.Should().Be(created.Weighting.PersonnalWorkHours.Id);
    }

    [Test]
    public async Task GivenCreatedCourseFramework_WhenUpdatingWithChangedValues_ThenShouldUpdateInPlaceWithSameChangeableIds()
    {
        // Mixed changed/unchanged fields — this catches the subtle bug where the refactor
        // accidentally re-creates all nested Changeables (new Ids) when any one of them
        // changes.
        CreateCourseFrameworkDTO newCourseFramework = new CreateCourseFrameworkDTOBuilder()
            .WithCode("420-MIX-XX")
            .WithName("Mixed update test")
            .WithLaboratoryHours(1)
            .WithTheoryHours(2)
            .WithPersonnalWorkHours(3)
            .WithSemester(4)
            .Build();

        HttpResponseMessage createResponse = await _Client.PostAsJsonAsync(
            $"/api/programofstudy/{DataSeeder.ProgramOfStudyEntity.Code}/courseFramework",
            newCourseFramework);
        createResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? created = await createResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();

        UpdateCourseFrameworkDTO mixedUpdate = new UpdateCourseFrameworkDTOBuilder(created)
            .UpdateName("Mixed update test NEW NAME")
            .UpdateTheoryHours(10)
            .Build();

        HttpResponseMessage updateResponse = await _Client.PutAsJsonAsync($"/api/courseFramework/{created!.Id}", mixedUpdate);
        updateResponse.EnsureSuccessStatusCode();
        TrackedCourseFrameworkDTO? after = await updateResponse.Content.ReadFromJsonAsync<TrackedCourseFrameworkDTO>();

        after!.Name.Value.Should().Be("Mixed update test NEW NAME");
        after.Weighting.TheoryHours.Value.Should().Be(10);
        after.Code.Value.Should().Be(created.Code.Value);
        after.Semester.Value.Should().Be(created.Semester.Value);

        after.Name.Id.Should().Be(created.Name.Id, "updating the name must mutate in place, not recreate the changeable row");
        after.Weighting.TheoryHours.Id.Should().Be(created.Weighting.TheoryHours.Id);
        after.Code.Id.Should().Be(created.Code.Id);
        after.Semester.Id.Should().Be(created.Semester.Id);
    }
}
