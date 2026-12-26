#!/usr/bin/env dotnet
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property SelfContained=false
#:property UseAppHost=false

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

#pragma warning disable CA1303 // Developer CLI messages are English only.

const string Project = "Host/Villsource.BuzMag.Migrations.PostgreSQL";
const string Startup = "Host/Villsource.BuzMag.Api";
const string Usage = """
    dotnet run --file src/MigrationHelper.cs -- [context] [name] [options]
      --list              Show module contexts and migration folders
      --dry-run           Preview without running EF
      --yes, -y           Skip confirmation
      --non-interactive   Never prompt (requires --yes or --dry-run)
      --no-color          Disable console colors
      --help, -h          Show this help
    Context accepts the full name or the prefix before DbContext.
    """;

bool ci = Environment.GetEnvironmentVariable("CI")?.ToUpperInvariant() is "TRUE" or "1" ||
    Environment.GetEnvironmentVariable("TF_BUILD") is not null ||
    Environment.GetEnvironmentVariable("JENKINS_URL") is not null;
bool interactive = !Console.IsInputRedirected && !Console.IsOutputRedirected && !ci && !args.Contains("--non-interactive");
bool color = interactive && !Console.IsErrorRedirected && !args.Contains("--no-color") &&
    Environment.GetEnvironmentVariable("NO_COLOR") is null && Environment.GetEnvironmentVariable("TERM") != "dumb";
args = args.Where(arg => arg is not "--no-color").ToArray();

try
{
    if (args.Contains("--help") || args.Contains("-h"))
    {
        Print(Usage, ConsoleColor.Cyan);
        return 0;
    }

    bool preview = args.Contains("--dry-run");
    bool approved = args.Contains("--yes") || args.Contains("-y");
    List<string> positional = [];
    foreach (string arg in args)
    {
        if (arg is "--list" or "--dry-run" or "--yes" or "-y" or "--non-interactive") continue;
        if (arg.StartsWith('-') || positional.Count == 2 || string.IsNullOrWhiteSpace(arg))
            throw new ArgumentException($"Unexpected argument '{arg}'.\n{Usage}");
        positional.Add(arg);
    }

    string source = SourceDirectory();
    string project = Path.Combine(source, Project);
    foreach (string path in new[] { project, Path.Combine(source, Startup) })
    {
        string file = Path.Combine(path, Path.GetFileName(path) + ".csproj");
        if (!File.Exists(file)) throw new FileNotFoundException($"Missing project {file}");
    }

    var targets = Discover(source, project);
    if (args.Contains("--list"))
    {
        if (args.Length != 1) throw new ArgumentException("Use --list by itself.");
        foreach (var target in targets) Print($"{target.Key,-32} {target.Value}", ConsoleColor.Cyan);
        return 0;
    }

    string query = positional.FirstOrDefault() ?? "";
    string? context = targets.Keys.FirstOrDefault(key =>
        key.Equals(query, StringComparison.OrdinalIgnoreCase) ||
        key.Equals(query + "DbContext", StringComparison.OrdinalIgnoreCase));
    if (context is null)
    {
        if (!interactive) throw new ArgumentException($"Missing or unknown context '{query}'. Use --list.");
        context = SelectContext(targets.Keys, query);
        if (context is null) return 130;
    }

    string? name = positional.ElementAtOrDefault(1);
    if (name is null && interactive)
    {
        Print("Migration name: ", ConsoleColor.Yellow, false);
        name = Console.ReadLine()?.Trim();
    }
    if (name is null || !IsIdentifier(name))
        throw new ArgumentException("Use ASCII letters, digits and underscores for the migration name. Start with a letter or underscore.");

    string folder = targets[context];
    string destination = Path.Combine(project, folder);
    if (Directory.Exists(destination) && Directory.EnumerateFiles(destination).Any(file =>
        Regex.IsMatch(Path.GetFileName(file), @"^\d{14}_" + name + @"\.cs$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)))
        throw new ArgumentException($"Migration '{name}' already exists in {folder}.");

    string manifest = Path.GetFullPath(Path.Combine(source, "..", ".config", "dotnet-tools.json"));
    using JsonDocument tools = JsonDocument.Parse(await File.ReadAllTextAsync(manifest).ConfigureAwait(false));
    string? version = tools.RootElement.GetProperty("tools").GetProperty("dotnet-ef").GetProperty("version").GetString();
    Print($"Add {name} for {context} in {Project}/{folder} using dotnet-ef {version}", ConsoleColor.Cyan);
    if (preview) return 0;
    if (!approved)
    {
        if (!interactive) throw new ArgumentException("Unattended execution requires --yes or --dry-run.");
        Print("Create migration? [y/N] ", ConsoleColor.Yellow, false);
        if (Console.ReadLine()?.Trim().ToUpperInvariant() is not ("Y" or "YES")) return 130;
    }

    string[] ef = ["tool", "run", "dotnet-ef", "--"];
    if (Run(source, [.. ef, "--version"]) != 0)
    {
        Print("Restoring repository tools...", ConsoleColor.Yellow);
        int restore = Run(source, ["tool", "restore", "--tool-manifest", manifest]);
        if (restore != 0) return restore;
    }

    int result = Run(source, [.. ef, "migrations", "add", name, "--project", Project,
        "--startup-project", Startup, "--context", context, "--output-dir", folder]);
    if (result == 0) Print($"Review the migration and snapshot in {destination}.", ConsoleColor.Green);
    return result;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
    or InvalidOperationException or System.ComponentModel.Win32Exception or JsonException or KeyNotFoundException)
{
    Print(error.Message, ConsoleColor.Red, error: true);
    return 1;
}

void Print(string message, ConsoleColor foreground, bool newline = true, bool error = false)
{
    TextWriter writer = error ? Console.Error : Console.Out;
    try
    {
        if (color) Console.ForegroundColor = foreground;
        writer.Write(newline ? message + Environment.NewLine : message);
    }
    finally
    {
        if (color) Console.ResetColor();
    }
}

static string SourceDirectory()
{
#if DEBUG
    // File-based runs can start outside the checkout. Release builds must relocate.
    static string SourceFile([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;
    if (File.Exists(SourceFile())) return Path.GetDirectoryName(SourceFile())!;
#endif
    foreach (string start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
    {
        for (DirectoryInfo? current = new(start); current is not null; current = current.Parent)
        {
            string source = Path.Combine(current.FullName, "src");
            if (File.Exists(Path.Combine(source, "Villsource.BuzMag.slnx"))) return source;
        }
    }
    throw new DirectoryNotFoundException("Run MigrationHelper from the BuzMag checkout.");
}

static bool IsIdentifier(string value) => Regex.IsMatch(value, @"\A[A-Za-z_][A-Za-z0-9_]*\z");

static SortedDictionary<string, string> Discover(string source, string project)
{
    const string Snapshot = "ModelSnapshot";
    var folders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (DirectoryInfo directory in new DirectoryInfo(project).EnumerateDirectories())
    {
        if (directory.Name is "bin" or "obj") continue;
        foreach (FileInfo file in directory.EnumerateFiles("*DbContextModelSnapshot.cs"))
        {
            string key = Path.GetFileNameWithoutExtension(file.Name)[..^Snapshot.Length];
            if (!folders.TryAdd(key, directory.Name)) throw new InvalidOperationException($"Multiple snapshots for {key}.");
        }
    }

    var targets = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    var roots = new[] { "Modules", "VillsourceModules" };
    foreach (DirectoryInfo module in roots.SelectMany(root => new DirectoryInfo(Path.Combine(source, root)).EnumerateDirectories()))
    {
        if (module.Name == "Templates") continue;
        var directories = module.EnumerateDirectories().SelectMany(runtime => runtime.EnumerateDirectories());
        foreach (DirectoryInfo directory in directories)
        {
            if (directory.Name is not ("Data" or "Persistence")) continue;
            foreach (FileInfo file in directory.EnumerateFiles("*DbContext.cs"))
            {
                string key = Path.GetFileNameWithoutExtension(file.Name);
                string folder = folders.GetValueOrDefault(key) ?? key[..^"DbContext".Length];
                if (!IsIdentifier(folder)) throw new InvalidOperationException($"Invalid folder for {key}.");
                if (!targets.TryAdd(key, folder)) throw new InvalidOperationException($"Ambiguous context {key}.");
            }
        }
    }
    if (targets.Count == 0) throw new InvalidOperationException("No module contexts found.");
    return targets;
}

string? SelectContext(IEnumerable<string> options, string search)
{
    Console.WriteLine("Type to filter, Up/Down to browse, Enter to select, Esc to cancel.");
    int index = 0;
    while (true)
    {
        string[] matches = options.Where(item => item.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
        string label = matches.Length == 0 ? "No matches" : $"{matches[index]} ({index + 1}/{matches.Length})";
        int width = Math.Max(1, Console.WindowWidth - 1);
        Print("\r" + $"[{search}] {label}".PadRight(width)[..width], ConsoleColor.Cyan, false);
        ConsoleKeyInfo key = Console.ReadKey(true);
        switch (key.Key)
        {
            case ConsoleKey.Escape: Console.WriteLine(); return null;
            case ConsoleKey.Enter when matches.Length > 0: Console.WriteLine(); return matches[index];
            case ConsoleKey.UpArrow when matches.Length > 0: index = (index + matches.Length - 1) % matches.Length; break;
            case ConsoleKey.DownArrow when matches.Length > 0: index = (index + 1) % matches.Length; break;
            case ConsoleKey.Backspace when search.Length > 0: search = search[..^1]; index = 0; break;
            default:
                if (char.IsAsciiLetterOrDigit(key.KeyChar) || key.KeyChar == '_') { search = string.Concat(search, key.KeyChar); index = 0; }
                break;
        }
    }
}

int Run(string source, string[] arguments)
{
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = source, UseShellExecute = false };
    if (!color)
    {
        start.Environment["NO_COLOR"] = "1";
        start.Environment["DOTNET_SYSTEM_CONSOLE_ALLOW_ANSI_COLOR_REDIRECTION"] = "0";
    }
    foreach (string argument in arguments) start.ArgumentList.Add(argument);
    using Process process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");
    process.WaitForExit();
    return process.ExitCode;
}
