#:property TargetFramework=net10.0
#:property PublishAot=false

using System.Diagnostics;
using System.Runtime.CompilerServices;

#pragma warning disable CA1303 // Test runner console messages.

string source = SourceDirectory();
string tool = Path.Combine(source, "MigrationHelper.cs");
string? binary = args.Length == 0 ? null : Path.GetFullPath(args.Single());
string inventory = await CheckAsync(true, "--list").ConfigureAwait(false);
Require(inventory == await CheckAsync(true, "--list", "--no-color").ConfigureAwait(false), "Plain list changed.");
string project = Path.Combine(source, "Host", "Villsource.BuzMag.Migrations.PostgreSQL");
foreach (string folder in Directory.EnumerateDirectories(project))
{
    foreach (string snapshot in Directory.EnumerateFiles(folder, "*DbContextModelSnapshot.cs"))
    {
        string context = Path.GetFileNameWithoutExtension(snapshot)[..^"ModelSnapshot".Length];
        Require(inventory.Contains(context.PadRight(32) + " " + Path.GetFileName(folder), StringComparison.Ordinal), context);
    }
}
Require(!inventory.Contains("BaseDbContext", StringComparison.Ordinal) &&
    !inventory.Contains("BuzMagTemplateDbContext", StringComparison.Ordinal), inventory);
foreach (string context in new[] { "tenant", "WebhookDbContext", "People" })
{
    string preview = await CheckAsync(true, context, "Preview", "--dry-run").ConfigureAwait(false);
    Require(preview.Contains("Add Preview", StringComparison.Ordinal), preview);
}
foreach (var (context, name, expected) in new[]
{
    ("Ten", "Preview", "unknown context"), ("Tenant", "../Invalid", "migration name"),
    ("Catalog", "InitialCatalog", "already exists"), ("Tenant", "Preview", "requires --yes")
})
{
    string failure = await CheckAsync(false, context, name, "--non-interactive").ConfigureAwait(false);
    Require(failure.Contains(expected, StringComparison.Ordinal), failure);
}
Console.WriteLine("Migration helper checks passed.");

async Task<string> CheckAsync(bool success, params string[] arguments)
{
    bool dll = binary?.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) == true;
    var start = new ProcessStartInfo(dll ? "dotnet" : binary ?? "dotnet")
    {
        WorkingDirectory = Path.GetTempPath(),
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false
    };
    if (binary is null)
    {
        foreach (string arg in new[] { "run", "--file", tool, "--" }) start.ArgumentList.Add(arg);
    }
    if (dll) start.ArgumentList.Add(binary!);
    foreach (string arg in arguments) start.ArgumentList.Add(arg);
    using Process child = Process.Start(start) ?? throw new InvalidOperationException("dotnet unavailable");
    Task<string> output = child.StandardOutput.ReadToEndAsync();
    Task<string> error = child.StandardError.ReadToEndAsync();
    await child.WaitForExitAsync().ConfigureAwait(false);
    string message = string.Join(Environment.NewLine, await Task.WhenAll(output, error).ConfigureAwait(false));
    Require((child.ExitCode == 0) == success, message);
    Require(!message.Contains('\u001b', StringComparison.Ordinal), "Redirected output contained terminal escapes.");
    return message;
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(Path.GetDirectoryName(path))!;
