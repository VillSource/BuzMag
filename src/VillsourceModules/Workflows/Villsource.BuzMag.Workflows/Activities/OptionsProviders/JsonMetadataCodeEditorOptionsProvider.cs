using System.Reflection;
using Elsa.Workflows.UIHints.CodeEditor;

namespace Villsource.BuzMag.Workflows.Activities.OptionsProviders;

/// <summary>
/// Configures the Elsa Studio code editor UI hint for JSON metadata fields on user action activities.
/// </summary>
public sealed class JsonMetadataCodeEditorOptionsProvider : CodeEditorOptionsProviderBase
{
    protected override string GetLanguage(PropertyInfo propertyInfo, object? context) => "json";

    protected override CodeEditorOptions GetCodeEditorOptions(PropertyInfo propertyInfo, object? context) =>
        new()
        {
            Language = "json",
            EditorHeight = EditorHeight.Default,
            SingleLineMode = false
        };
}
