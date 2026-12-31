using Villsource.Tool.UniqueKey;
using Vogen;

[assembly: VogenDefaults(
    conversions: Conversions.Default | Conversions.EfCoreValueConverter,
    toPrimitiveCasting: CastOperator.Explicit,
    fromPrimitiveCasting: CastOperator.Explicit,
    parsableForStrings: ParsableForStrings.GenerateMethodsAndInterface,
    parsableForPrimitives: ParsableForPrimitives.HoistMethodsAndInterfaces,
    tryFromGeneration: TryFromGeneration.GenerateBoolAndErrorOrMethods,
    isInitializedMethodGeneration: IsInitializedMethodGeneration.Generate)]

namespace Villsource.BuzMag.Approval.Domain.Identifiers;

[ValueObject<Guid>]
public readonly partial struct ApprovalDocumentId
{
    public static ApprovalDocumentId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => ApprovalIdValidation.ValidateGuid(value, nameof(ApprovalDocumentId));
}

[ValueObject<Guid>]
public readonly partial struct ApprovalStageId
{
    public static ApprovalStageId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => ApprovalIdValidation.ValidateGuid(value, nameof(ApprovalStageId));
}

[ValueObject<Guid>]
public readonly partial struct ApprovalReviewId
{
    public static ApprovalReviewId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => ApprovalIdValidation.ValidateGuid(value, nameof(ApprovalReviewId));
}

[ValueObject<Guid>]
public readonly partial struct ApprovalLogId
{
    public static ApprovalLogId NewV7() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid value) => ApprovalIdValidation.ValidateGuid(value, nameof(ApprovalLogId));
}

[ValueObject<string>]
public readonly partial struct ApprovalDocumentRefId
{
    public static ApprovalDocumentRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => ApprovalIdValidation.NormalizeRefId(input);

    private static Validation Validate(string value) => ApprovalIdValidation.ValidateRefId(value, nameof(ApprovalDocumentRefId));
}

[ValueObject<string>]
public readonly partial struct ApprovalStageRefId
{
    public static ApprovalStageRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => ApprovalIdValidation.NormalizeRefId(input);

    private static Validation Validate(string value) => ApprovalIdValidation.ValidateRefId(value, nameof(ApprovalStageRefId));
}

[ValueObject<string>]
public readonly partial struct ApprovalReviewRefId
{
    public static ApprovalReviewRefId Next() => From(VillsourceId.NextKey());

    private static string NormalizeInput(string input) => ApprovalIdValidation.NormalizeRefId(input);

    private static Validation Validate(string value) => ApprovalIdValidation.ValidateRefId(value, nameof(ApprovalReviewRefId));
}

internal static class ApprovalIdValidation
{
    public static Validation ValidateGuid(Guid value, string typeName) =>
        value == Guid.Empty
            ? Validation.Invalid($"{typeName} cannot be empty.")
            : Validation.Ok;

    public static string NormalizeRefId(string input) =>
        input?.Trim() ?? string.Empty;

    public static Validation ValidateRefId(string value, string typeName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Validation.Invalid($"{typeName} is required.");
        }

        if (value.Length > VillsourceId.KeySizes)
        {
            return Validation.Invalid($"{typeName} exceeds maximum length of {VillsourceId.KeySizes} characters.");
        }

        return Validation.Ok;
    }
}
