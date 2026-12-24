using System.Text.Json;
using System.Text.Json.Serialization;

namespace Villsource.FSH.Modules.People.Domain.Transactions;

public static class WorkforceTransactionRules
{
    public const int MaxReasonCodeLength = 100;
    public const int MaxSummaryLength = 300;
    public const int MaxNotesLength = 1000;
    public const int MaxSourceDocumentRefLength = 150;

    private static readonly JsonSerializerOptions SnapshotJsonOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string? SerializeSnapshot<T>(T? snapshot) =>
        snapshot is null ? null : JsonSerializer.Serialize(snapshot, SnapshotJsonOptions);
}
