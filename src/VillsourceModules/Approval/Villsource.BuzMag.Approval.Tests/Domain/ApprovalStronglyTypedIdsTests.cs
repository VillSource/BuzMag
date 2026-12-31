using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Events;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.BuzMag.Approval.Domain.Specs;
using Villsource.BuzMag.Approval.Domain.ValueObjects;
using Villsource.Tool.UniqueKey;
using Xunit;

namespace Villsource.BuzMag.Approval.Tests.Domain;

public sealed class ApprovalStronglyTypedIdsTests
{
    [Fact]
    public void GuidIds_NewV7_Produces_NonEmpty_Version7_Uuids_And_Guards_Empty()
    {
        ApprovalDocumentId docId = ApprovalDocumentId.NewV7();
        ApprovalStageId stageId = ApprovalStageId.NewV7();
        ApprovalReviewId reviewId = ApprovalReviewId.NewV7();
        ApprovalLogId logId = ApprovalLogId.NewV7();

        docId.IsEmpty.ShouldBeFalse();
        docId.Value.Version.ShouldBe(7);
        stageId.Value.Version.ShouldBe(7);
        reviewId.Value.Version.ShouldBe(7);
        logId.Value.Version.ShouldBe(7);

        docId.ThrowIfEmpty().ShouldBe(docId);

        ApprovalDocumentId.Empty.IsEmpty.ShouldBeTrue();
        default(ApprovalDocumentId).IsEmpty.ShouldBeTrue();
        Should.Throw<ArgumentException>(() => ApprovalDocumentId.Empty.ThrowIfEmpty("docId"));
        Should.Throw<ArgumentException>(() => default(ApprovalStageId).ThrowIfEmpty("stageId"));
        Should.Throw<ArgumentException>(() => default(ApprovalReviewId).ThrowIfEmpty("reviewId"));
        Should.Throw<ArgumentException>(() => default(ApprovalLogId).ThrowIfEmpty("logId"));
    }

    [Fact]
    public void GuidId_Supports_Span_Parsing_Formatting_And_Utf8_Formatting()
    {
        ApprovalDocumentId original = ApprovalDocumentId.NewV7();

        Span<char> charBuffer = stackalloc char[36];
        original.TryFormat(charBuffer, out int charsWritten, default, CultureInfo.InvariantCulture).ShouldBeTrue();
        charsWritten.ShouldBe(36);

        ApprovalDocumentId.TryParse(charBuffer, CultureInfo.InvariantCulture, out ApprovalDocumentId parsedFromSpan)
            .ShouldBeTrue();
        parsedFromSpan.ShouldBe(original);

        Span<byte> utf8Buffer = stackalloc byte[36];
        original.TryFormat(utf8Buffer, out int bytesWritten, default, CultureInfo.InvariantCulture).ShouldBeTrue();
        bytesWritten.ShouldBe(36);
        Encoding.UTF8.GetString(utf8Buffer).ShouldBe(original.Value.ToString());
    }

    [Fact]
    public void GuidId_Supports_SystemTextJson_TypeConverter_And_EfCoreValueConverter()
    {
        ApprovalStageId original = ApprovalStageId.NewV7();

        string json = JsonSerializer.Serialize(original);
        json.ShouldBe($"\"{original.Value}\"");
        JsonSerializer.Deserialize<ApprovalStageId>(json).ShouldBe(original);

        var map = new Dictionary<ApprovalStageId, string> { [original] = "Stage 1" };
        string mapJson = JsonSerializer.Serialize(map);
        Dictionary<ApprovalStageId, string>? deserializedMap =
            JsonSerializer.Deserialize<Dictionary<ApprovalStageId, string>>(mapJson);
        deserializedMap.ShouldNotBeNull();
        deserializedMap[original].ShouldBe("Stage 1");

        TypeConverter converter = TypeDescriptor.GetConverter(typeof(ApprovalStageId));
        converter.CanConvertFrom(typeof(string)).ShouldBeTrue();
        converter.CanConvertFrom(typeof(Guid)).ShouldBeTrue();
        converter.ConvertFrom(original.Value.ToString()).ShouldBe(original);
        converter.ConvertFrom(original.Value).ShouldBe(original);
        converter.ConvertTo(original, typeof(Guid)).ShouldBe(original.Value);

        var efConverter = new ApprovalStageId.EfCoreValueConverter();
        Guid providerValue = (Guid)efConverter.ConvertToProvider(original)!;
        providerValue.ShouldBe(original.Value);
        ((ApprovalStageId)efConverter.ConvertFromProvider(providerValue)!).ShouldBe(original);
    }

    [Fact]
    public void RefIds_Next_From_TryFrom_And_Guards_Work_As_Expected()
    {
        ApprovalDocumentRefId docRef = ApprovalDocumentRefId.Next();
        ApprovalStageRefId stageRef = ApprovalStageRefId.Next();
        ApprovalReviewRefId reviewRef = ApprovalReviewRefId.Next();

        docRef.IsEmpty.ShouldBeFalse();
        VillsourceId.IsKeyValidate(docRef.Value).ShouldBeTrue();
        VillsourceId.IsKeyValidate(stageRef.Value).ShouldBeTrue();
        VillsourceId.IsKeyValidate(reviewRef.Value).ShouldBeTrue();

        ApprovalDocumentRefId trimmed = ApprovalDocumentRefId.From($"  {docRef.Value}  ");
        trimmed.ShouldBe(docRef);

        ApprovalDocumentRefId.TryFrom($"  {docRef.Value} ", out ApprovalDocumentRefId parsed).ShouldBeTrue();
        parsed.ShouldBe(docRef);

        ApprovalDocumentRefId.TryFrom(null, out _).ShouldBeFalse();
        ApprovalDocumentRefId.TryFrom("   ", out _).ShouldBeFalse();
        ApprovalDocumentRefId.TryFrom(new string('A', VillsourceId.KeySizes + 1), out _).ShouldBeFalse();

        Should.Throw<ArgumentException>(() => ApprovalDocumentRefId.From("   "));
        Should.Throw<ArgumentException>(() => ApprovalDocumentRefId.From(new string('A', VillsourceId.KeySizes + 1)));
        Should.Throw<ArgumentException>(() => default(ApprovalDocumentRefId).ThrowIfEmpty("docRef"));
    }

    [Fact]
    public void RefId_Supports_SystemTextJson_TypeConverter_And_EfCoreValueConverter()
    {
        ApprovalReviewRefId original = ApprovalReviewRefId.Next();

        string json = JsonSerializer.Serialize(new { reviewRefId = original });
        json.ShouldBe($"{{\"reviewRefId\":\"{original.Value}\"}}");
        JsonSerializer.Deserialize<ApprovalReviewRefId>($"\"{original.Value}\"").ShouldBe(original);

        TypeConverter converter = TypeDescriptor.GetConverter(typeof(ApprovalReviewRefId));
        converter.CanConvertFrom(typeof(string)).ShouldBeTrue();
        converter.ConvertFrom(original.Value).ShouldBe(original);
        converter.ConvertTo(original, typeof(string)).ShouldBe(original.Value);

        var efConverter = new ApprovalReviewRefId.EfCoreValueConverter();
        string providerValue = (string)efConverter.ConvertToProvider(original)!;
        providerValue.ShouldBe(original.Value);
        ((ApprovalReviewRefId)efConverter.ConvertFromProvider(providerValue)!).ShouldBe(original);
    }

    [Fact]
    public void Aggregate_Populates_StronglyTyped_Ids_Across_Entities_Logs_And_Events()
    {
        DateTimeOffset nowUtc = new(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);
        ApprovalDocument doc = ApprovalDocumentLifecycleTests.CreateSubmittedDocument();

        doc.Id.IsEmpty.ShouldBeFalse();
        doc.ReferenceId.IsEmpty.ShouldBeFalse();

        ApprovalDocumentSubmittedDomainEvent submittedEvent = doc.DomainEvents
            .OfType<ApprovalDocumentSubmittedDomainEvent>()
            .Single();
        submittedEvent.DocumentId.ShouldBe(doc.Id);
        submittedEvent.DocumentRefId.ShouldBe(doc.ReferenceId);

        ApprovalStage stage = doc.OpenStage(
            OpenApprovalStageSpec.Create("Stage 1", StageQuorum.ForApprovers(ApprovalStageMode.Single, 1)),
            nowUtc.AddMinutes(1));
        stage.Id.IsEmpty.ShouldBeFalse();
        stage.ReferenceId.IsEmpty.ShouldBeFalse();
        stage.ApprovalDocumentId.ShouldBe(doc.Id);

        ApprovalReview review = doc.AssignReviewer(
            stage,
            ReviewerAssignment.Create("u-rev", "Reviewer", "Direct"),
            dueAtUtc: null,
            nowUtc.AddMinutes(2));
        review.Id.IsEmpty.ShouldBeFalse();
        review.ReferenceId.IsEmpty.ShouldBeFalse();
        review.ApprovalDocumentId.ShouldBe(doc.Id);
        review.ApprovalStageId.ShouldBe(stage.Id);

        ApprovalLog commentLog = doc.AddComment(
            stage.Id,
            review.Id,
            ApprovalActor.RequiredUser("u-rev", "P-REV", "Reviewer"),
            "Checking details",
            nowUtc.AddMinutes(3));
        commentLog.Id.IsEmpty.ShouldBeFalse();
        commentLog.ApprovalDocumentId.ShouldBe(doc.Id);
        commentLog.ApprovalStageId.ShouldBe(stage.Id);
        commentLog.ApprovalReviewId.ShouldBe(review.Id);
    }
}
