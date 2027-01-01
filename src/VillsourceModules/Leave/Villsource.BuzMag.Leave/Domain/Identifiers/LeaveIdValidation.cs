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

namespace Villsource.BuzMag.Leave.Domain.Identifiers;

internal static class LeaveIdValidation
{
    public static Validation ValidateGuid(Guid value, string typeName) =>
        value == Guid.Empty
            ? Validation.Invalid($"{typeName} cannot be empty.")
            : Validation.Ok;

    public static string NormalizeTrimmed(string input) =>
        input?.Trim() ?? string.Empty;

    public static Validation ValidateEntityRefId(string value, string typeName)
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

    public static Validation ValidateExternalRefId(string value, string typeName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Validation.Invalid($"{typeName} is required.");
        }

        if (value.Length > LeaveRules.MaxRefIdLength)
        {
            return Validation.Invalid($"{typeName} exceeds maximum length of {LeaveRules.MaxRefIdLength} characters.");
        }

        return Validation.Ok;
    }
}
