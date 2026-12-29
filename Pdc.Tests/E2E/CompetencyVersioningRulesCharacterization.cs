using FluentAssertions;
using Pdc.Application.DTOS;
using Pdc.Application.DTOS.Common;
using Pdc.Domain.DTOS.Common;
using Pdc.Domain.Enums;
using Pdc.Tests.Utils;
using System.Net.Http.Json;
using TestDataSeeder;
using TestDataSeeder.Builders.DTOS;

namespace Pdc.E2ETests;

/// <summary>
/// Characterization tests for the <c>ATrackedChangeApplier</c> / <c>ChangeDetailsTracker</c>
/// rules that currently live in Pdc.Infrastructure/ChangeTracker and are the target of the
/// upcoming "move versioning logic to the Application layer" refactor.
///
/// Each test isolates a single branch of the business rules so the refactor can be driven
/// by exactly one failing test at a time:
///
///  - <c>ATrackedChangeApplier.Update</c> line 42–52 — collapse Add+Update within the same version.
///  - <c>ATrackedChangeApplier.Update</c> line 42–52 — collapse Update+Update within the same version.
///  - <c>ATrackedChangeApplier.Delete</c> line 143–149 — hard-delete an entity added in this version.
///  - <c>ATrackedChangeApplier.Delete</c> line 95–113 — revert an updated entity's value then mark Delete.
///  - <c>ATrackedChangeApplier.Delete</c> line 121–129 — don't duplicate Delete ChangeDetails.
///  - <c>ChangeDetailsTracker.TrackUpdate</c> line 17 — no ChangeDetail when value is unchanged.
///
/// All tests go through the HTTP surface so they exercise the full
/// controller → use-case → repository → applier pipeline the way the UI does.
/// </summary>
[TestFixture]
public class CompetencyVersioningRulesCharacterization : ApiTestBase
{
    private static string ProgramCode => DataSeeder.ProgramOfStudyEntity.Code;

    [Test]
    public async Task GivenPublishedV1_WhenAddingThenUpdatingNewElementInSameV2Draft_ThenOnlyOneAddChangeDetailExists()
    {
        // Rule: ATrackedChangeApplier.Update, case ChangeType.Add — editing a value that
        // was *created* in this draft version must not emit a separate Update ChangeDetail;
        // the Add row already records the new value, so history reads as a single Add.
        CompetencyDTO v1 = await CreateAndPublishV1();

        CompetencyDTO v2DraftAfterAdd = await FetchDraftOfPublishedCompetency(v1.Code);
        ChangeableDTO<string> newRealisationContext = new ChangeableDTOBuilder<string>()
            .WithValue("brand-new RC initial value")
            .Build();
        v2DraftAfterAdd.RealisationContexts.Add(newRealisationContext);
        await Put(v2DraftAfterAdd);

        // Fetch and update the same new element — DON'T use its post-save DTO, we need
        // its *persisted* Id so the server resolves it as an existing (added-in-V2)
        // changeable, not as yet another add.
        CompetencyDTO v2DraftReloaded = await Get(v1.Code);
        ChangeableDTO<string> addedElement = v2DraftReloaded.RealisationContexts
            .Single(x => x.Value == "brand-new RC initial value");
        addedElement.Value = "brand-new RC updated value";
        await Put(v2DraftReloaded);

        CompetencyDTO v2Diff = await GetDiff(v1.Code, 2);

        List<ChangeDetailDTO> detailsForAddedElement = v2Diff.ChangeDetails
            .Where(cd => cd.ChangeableId == addedElement.Id!.Value)
            .ToList();

        detailsForAddedElement.Should().HaveCount(1, "Add+Update in the same version must collapse to a single Add row");
        detailsForAddedElement.Single().ChangeType.Should().Be(ChangeType.Add);
        v2Diff.RealisationContexts.Single(x => x.Id == addedElement.Id).Value
            .Should().Be("brand-new RC updated value", "the current value must reflect the latest edit");
    }

    [Test]
    public async Task GivenPublishedV1_WhenUpdatingExistingElementTwiceInSameV2Draft_ThenSingleUpdateDetailPreservesOriginalOldValue()
    {
        // Rule: ATrackedChangeApplier.Update, case ChangeType.Update — a second edit of
        // an already-updated-in-this-version changeable must NOT overwrite the OldValue
        // recorded by the first edit. History must read "V1-value → latest-value",
        // never "intermediate-value → latest-value".
        CompetencyDTO v1 = await CreateAndPublishV1();
        CompetencyDTO v2Draft = await FetchDraftOfPublishedCompetency(v1.Code);

        ChangeableDTO<string> existingRC = v2Draft.RealisationContexts.First();
        string originalV1Value = existingRC.Value;
        existingRC.Value = "first edit in V2";
        await Put(v2Draft);

        CompetencyDTO v2Reloaded = await Get(v1.Code);
        ChangeableDTO<string> sameRC = v2Reloaded.RealisationContexts.Single(x => x.Id == existingRC.Id);
        sameRC.Value = "second edit in V2";
        await Put(v2Reloaded);

        CompetencyDTO v2Diff = await GetDiff(v1.Code, 2);
        List<ChangeDetailDTO> detailsForRC = v2Diff.ChangeDetails
            .Where(cd => cd.ChangeableId == existingRC.Id!.Value)
            .ToList();

        detailsForRC.Should().HaveCount(1, "two Updates in the same version collapse to one row");
        detailsForRC.Single().ChangeType.Should().Be(ChangeType.Update);
        detailsForRC.Single().OldValue.Should().Be(
            originalV1Value,
            "OldValue must remain the value at the start of this version — never the intermediate first edit");
        v2Diff.RealisationContexts.Single(x => x.Id == existingRC.Id).Value
            .Should().Be("second edit in V2");
    }

    [Test]
    public async Task GivenPublishedV1_WhenAddingThenDeletingNewElementInSameV2Draft_ThenNoChangeDetailExistsForThatElement()
    {
        // Rule: ATrackedChangeApplier.DeleteAddedChangeablesOnThisVersion (line 143–149)
        // — an entity added AND deleted in the same version is hard-removed; no Add
        // row, no Delete row. The version history must look as if the entity never
        // existed at all.
        CompetencyDTO v1 = await CreateAndPublishV1();

        CompetencyDTO v2Draft = await FetchDraftOfPublishedCompetency(v1.Code);
        v2Draft.RealisationContexts.Add(new ChangeableDTOBuilder<string>()
            .WithValue("ephemeral RC - will be deleted same version")
            .Build());
        await Put(v2Draft);

        CompetencyDTO afterAdd = await Get(v1.Code);
        ChangeableDTO<string> ephemeral = afterAdd.RealisationContexts
            .Single(x => x.Value == "ephemeral RC - will be deleted same version");
        Guid ephemeralId = ephemeral.Id!.Value;
        afterAdd.RealisationContexts.Remove(ephemeral);
        await Put(afterAdd);

        CompetencyDTO v2Diff = await GetDiff(v1.Code, 2);
        v2Diff.ChangeDetails.Where(cd => cd.ChangeableId == ephemeralId)
            .Should().BeEmpty("an added-then-deleted entity in the same version produces no history row");
        v2Diff.RealisationContexts.Any(x => x.Id == ephemeralId)
            .Should().BeFalse("the ephemeral entity must not be persisted");
    }

    [Test]
    public async Task GivenPublishedV1_WhenUpdatingThenDeletingElementInSameV2Draft_ThenEntityValueRevertsToV1AndChangeTypeIsDelete()
    {
        // Rule: ATrackedChangeApplier.DeleteUpdatedChangeablesOnThisVersion (line 95–113)
        // — if an entity was updated THEN deleted in the same version, the previously
        // existing Update ChangeDetail is mutated into a Delete, and the entity's stored
        // Value is reverted to the OldValue captured by the Update. The audit trail then
        // reads "V1-value → deleted" instead of "V1-value → intermediate-value → deleted".
        //
        // NOTE: the current implementation also sets ChangeDetail.OldValue = null on this
        // transition (line 109), which looks like a bug — the resulting Delete row
        // doesn't record what the entity was before the version started. This test
        // deliberately does NOT lock that behavior in, so the refactor is free to
        // preserve the V1 value in OldValue when it rewrites this rule.
        CompetencyDTO v1 = await CreateAndPublishV1();
        CompetencyDTO v2Draft = await FetchDraftOfPublishedCompetency(v1.Code);

        ChangeableDTO<string> existingRC = v2Draft.RealisationContexts.First();
        Guid existingRCId = existingRC.Id!.Value;
        string originalV1Value = existingRC.Value;

        existingRC.Value = "transient edit before delete";
        await Put(v2Draft);

        CompetencyDTO afterUpdate = await Get(v1.Code);
        afterUpdate.RealisationContexts.Remove(
            afterUpdate.RealisationContexts.Single(x => x.Id == existingRCId));
        await Put(afterUpdate);

        CompetencyDTO v2Diff = await GetDiff(v1.Code, 2);
        List<ChangeDetailDTO> detailsForRC = v2Diff.ChangeDetails
            .Where(cd => cd.ChangeableId == existingRCId)
            .ToList();

        detailsForRC.Should().HaveCount(1, "Update+Delete in the same version collapse to one history row");
        detailsForRC.Single().ChangeType.Should().Be(ChangeType.Delete, "the single row must be a Delete, not an Update");

        // Deleted entities are still present in the /v{n} diff payload — assert the value
        // was reverted so the diff shows "removed value = V1-value" as expected by readers.
        v2Diff.RealisationContexts.Single(x => x.Id == existingRCId).Value
            .Should().Be(
                originalV1Value,
                "the stored Value must be reverted to what the entity held at the start of the version — the transient edit must not survive");
    }

    [Test]
    public async Task GivenPublishedV1_WhenDeletingSameElementTwiceInSameV2Draft_ThenNoDuplicateDeleteChangeDetailExists()
    {
        // Rule: ATrackedChangeApplier.FindDeletedChangeablesOnPreviousVersion (line 121–129)
        // — a second PUT on the same V2 draft with the element still missing must NOT
        // create a second Delete ChangeDetail for the same changeable.
        CompetencyDTO v1 = await CreateAndPublishV1();
        CompetencyDTO v2Draft = await FetchDraftOfPublishedCompetency(v1.Code);

        Guid deletedRCId = v2Draft.RealisationContexts.First().Id!.Value;
        v2Draft.RealisationContexts.Remove(v2Draft.RealisationContexts.First());
        await Put(v2Draft);

        CompetencyDTO afterFirstDelete = await Get(v1.Code);
        await Put(afterFirstDelete);

        CompetencyDTO v2Diff = await GetDiff(v1.Code, 2);
        v2Diff.ChangeDetails.Where(cd => cd.ChangeableId == deletedRCId && cd.ChangeType == ChangeType.Delete)
            .Should().HaveCount(1, "re-sending a PUT with the element still missing must not duplicate the Delete history row");
    }

    [Test]
    public async Task GivenPublishedV1_WhenUpdatingValueToIdenticalValueInV2Draft_ThenNoUpdateChangeDetailIsCreated()
    {
        // Rule: ChangeDetailsTracker.TrackUpdate line 17 —
        // `if (entity.Value != oldValue) { Create(...) }`.
        // An update that doesn't actually change the value must be a no-op for the
        // audit trail. A regression here would flood version diffs with noise.
        CompetencyDTO v1 = await CreateAndPublishV1();
        CompetencyDTO v2Draft = await FetchDraftOfPublishedCompetency(v1.Code);

        ChangeableDTO<string> rc = v2Draft.RealisationContexts.First();
        Guid rcId = rc.Id!.Value;
        rc.Value = rc.Value; // explicit no-op edit
        await Put(v2Draft);

        CompetencyDTO v2Diff = await GetDiff(v1.Code, 2);
        v2Diff.ChangeDetails.Where(cd => cd.ChangeableId == rcId && cd.ChangeType == ChangeType.Update)
            .Should().BeEmpty("a no-op edit must not create an Update ChangeDetail");
    }

    // ---------- helpers ----------

    // Deterministic per-test code to avoid colliding with the random-code generator
    // used by CompetencyDTOBuilder.Build(). Shared ApiTestBase fixture + in-memory DB
    // means all tests see each other's data.
    private async Task<CompetencyDTO> CreateAndPublishV1([System.Runtime.CompilerServices.CallerMemberName] string callerName = "")
    {
        // The validator requires exactly 4 chars matching [0-9A-Z]{4} on competency code.
        // We derive a stable 4-char code from the caller name hash.
        string code = $"V{Math.Abs(callerName.GetHashCode()):X}".PadRight(4, 'Z').Substring(0, 4);
        CompetencyDTO toCreate = CompetencyUtils.CreateCompetency();
        toCreate.Code = code;
        HttpResponseMessage createResponse = await _Client.PostAsJsonAsync(
            $"/api/programofstudy/{ProgramCode}/competency", toCreate);
        createResponse.EnsureSuccessStatusCode();
        CompetencyDTO created = (await createResponse.Content.ReadFromJsonAsync<CompetencyDTO>())!;

        HttpResponseMessage publishResponse = await _Client.PostAsync(
            $"/api/changeRecord/publish/{created.ChangeRecordId!.Value}", null);
        publishResponse.EnsureSuccessStatusCode();
        return created;
    }

    /// <summary>
    /// Sends an empty-diff PUT on a published competency so the server creates the next
    /// draft (V2) ChangeRecord. Returns the draft DTO ready for mutation.
    /// </summary>
    private async Task<CompetencyDTO> FetchDraftOfPublishedCompetency(string code)
    {
        CompetencyDTO current = await Get(code);
        HttpResponseMessage putResponse = await _Client.PutAsJsonAsync(
            $"/api/programofstudy/{ProgramCode}/competency/{code}", current);
        putResponse.EnsureSuccessStatusCode();
        return await Get(code);
    }

    private async Task<CompetencyDTO> Get(string code)
    {
        HttpResponseMessage getResponse = await _Client.GetAsync(
            $"/api/programofstudy/{ProgramCode}/competency/{code}");
        getResponse.EnsureSuccessStatusCode();
        return (await getResponse.Content.ReadFromJsonAsync<CompetencyDTO>())!;
    }

    private async Task<CompetencyDTO> GetDiff(string code, int versionNumber)
    {
        HttpResponseMessage getResponse = await _Client.GetAsync(
            $"/api/programofstudy/{ProgramCode}/competency/{code}/v{versionNumber}");
        getResponse.EnsureSuccessStatusCode();
        return (await getResponse.Content.ReadFromJsonAsync<CompetencyDTO>())!;
    }

    private async Task Put(CompetencyDTO dto)
    {
        HttpResponseMessage response = await _Client.PutAsJsonAsync(
            $"/api/programofstudy/{ProgramCode}/competency/{dto.Code}", dto);
        response.EnsureSuccessStatusCode();
    }
}
