using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EngLoopKit.Core;
using EngLoopKit.Components.Overlay;

namespace EngLoopKit.Tool;

/// <summary>
/// Private overlay installation, verification, pack, and unpack commands. This is the
/// product-specific vertical over the generic <c>Components.Overlay</c> archive/path
/// component. It deliberately uses local Git excludes and hooks; it never edits tracked
/// .gitignore files or an existing ELK/Spec Kit installation.
/// </summary>
public static class OverlayCommands
{
    public static string? LastError { get; private set; }

    private static readonly string[] ArchiveRoots =
    [
        ".engloop",
        ".engloop-overlay",
        ".config/dotnet-tools.json",
        "NORTHSTAR.md",
        "LEARNINGS.md",
    ];

    private static readonly string[] CleanOnlyManagedRoots =
    [
        ".specify",
        ".github/agents",
        ".github/prompts",
        ".vscode/settings.json",
    ];

    private static readonly string[] SharedHostPaths =
    [
        ".specify/extensions/.registry",
        ".specify/extensions.yml",
    ];

    private static readonly string[] ArchiveExcludePatterns =
    [
        "/.engloop/",
        "/.engloop-overlay/",
        "/.config/dotnet-tools.json",
        "/NORTHSTAR.md",
        "/LEARNINGS.md",
    ];

    private static readonly string[] HookNames = ["pre-commit", "pre-push"];

    private sealed record DirectorySnapshot(string RelativeDirectory, IReadOnlyDictionary<string, byte[]> Files, IReadOnlySet<string> Directories);
    private sealed record HookSnapshot(string HookName, byte[]? Content, byte[]? PriorContent);
    private sealed record RemovalItem(string RelativePath, string FullPath, bool IsDirectory);

    private static readonly string[] PrivateCommands =
        [.. ValidationCommands.ExpectedIds, "speckit.sek.model", "speckit.sek.explore", "speckit.sek.verify"];

    private static string NormalizeHostMode(string mode)
    {
        if (mode is "clean" or "coexist") return mode;
        throw new InvalidOperationException("overlay-invalid-host-mode");
    }

    private static string[] GetManagedRoots(string hostMode)
    {
        var roots = ArchiveRoots.ToList();
        if (hostMode == "clean")
        {
            roots.AddRange(CleanOnlyManagedRoots);
        }
        else
        {
            roots.Add(".specify/extensions/engloop");
            roots.Add(".specify/extensions/sek");
            roots.AddRange(PrivateCommands.Select(id => ".github/agents/" + id + ".agent.md"));
            roots.AddRange(PrivateCommands.Select(id => ".github/prompts/" + id + ".prompt.md"));
        }
        return roots.ToArray();
    }

    private static string[] GetExcludePatterns(string hostMode)
    {
        var patterns = ArchiveExcludePatterns.ToList();
        if (hostMode == "clean")
        {
            patterns.AddRange(["/.specify/", "/.github/agents/", "/.github/prompts/", "/.vscode/settings.json"]);
        }
        else
        {
            patterns.AddRange(SharedHostPaths.Select(path => "/" + path));
            patterns.Add("/.specify/extensions/engloop/");
            patterns.Add("/.specify/extensions/sek/");
            patterns.AddRange(PrivateCommands.Select(id => "/.github/agents/" + id + ".agent.md"));
            patterns.AddRange(PrivateCommands.Select(id => "/.github/prompts/" + id + ".prompt.md"));
        }
        return patterns.ToArray();
    }

    public static int Execute(string[] args)
    {
        LastError = null;
        if (args.Length == 0)
        {
            LastError = "Usage: engloopkit overlay <install|upgrade|register|verify|pack|unpack|remove|status> [options]";
            Console.Error.WriteLine(LastError);
            return 1;
        }

        try
        {
            return args[0] switch
            {
                "install" => Install(args[1..], upgrade: false),
                "upgrade" => Install(args[1..], upgrade: true),
                "register" => Register(args[1..]),
                "verify" => Verify(args[1..]),
                "pack" => Pack(args[1..]),
                "unpack" => Unpack(args[1..]),
                "remove" => Remove(args[1..]),
                "status" => Status(args[1..]),
                _ => Fail("overlay-invalid-command"),
            };
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int Remove(string[] args)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        var manifest = ReadManifest(root);
        var expectedConfirmation = $"REMOVE-OVERLAY:{manifest.RepositoryId}@{manifest.BaseRevision}";
        var confirmation = RequireOption(args, "--confirm");
        if (!string.Equals(confirmation, expectedConfirmation, StringComparison.Ordinal))
        {
            return Fail("overlay-remove-confirmation-mismatch");
        }

        _ = EnsureProtected(root, manifest, "all");
        var items = BuildRemovalPlan(root, manifest);
        var excludePath = GetGitPath(root, "info/exclude");
        var originalExclude = ReadExclude(excludePath);
        var remainingExclude = WithoutExcludeBlock(originalExclude);
        var hookSnapshots = CaptureHookSnapshots(root);
        var quarantine = GetGitPath(root, "elk-overlay-remove-" + Guid.NewGuid().ToString("N"));
        var moved = new List<(string Source, string Quarantine, bool Directory)>();

        PreflightRemovalHooks(root, manifest.HookNames);
        Directory.CreateDirectory(quarantine);
        try
        {
            if (manifest.HostMode == "coexist")
            {
                CaptureSharedHostFilesForRollback(root, quarantine);
                if (!HasTrackedSharedHostMetadata(root))
                {
                    Run("specify", root, "extension", "remove", "engloop", "--force");
                    if (manifest.ManagedRoots.Contains(".specify/extensions/sek"))
                        Run("specify", root, "extension", "remove", "sek", "--force");
                    AssertSharedHostFilesPreserved(root, quarantine, manifest);
                }
            }

            foreach (var item in items.Where(item => !string.Equals(item.RelativePath, ".engloop-overlay", StringComparison.OrdinalIgnoreCase)))
            {
                MoveToQuarantine(item.FullPath, Path.Combine(quarantine, "owned", item.RelativePath.Replace('/', Path.DirectorySeparatorChar)), item.IsDirectory, moved);
            }

            RestoreOverlayHooks(root, manifest.HookNames);
            File.WriteAllText(excludePath, remainingExclude);

            var overlayItem = items.FirstOrDefault(item => string.Equals(item.RelativePath, ".engloop-overlay", StringComparison.OrdinalIgnoreCase));
            if (overlayItem is not null)
            {
                MoveToQuarantine(overlayItem.FullPath, Path.Combine(quarantine, "owned", ".engloop-overlay"), overlayItem.IsDirectory, moved);
            }

            foreach (var item in items)
            {
                if (File.Exists(item.FullPath) || Directory.Exists(item.FullPath))
                {
                    throw new InvalidOperationException($"overlay-remove-path-remains:{item.RelativePath}");
                }
            }
            Directory.Delete(quarantine, recursive: true);
            Console.WriteLine("OVERLAY_REMOVE_PASS");
            return 0;
        }
        catch
        {
            RestoreMovedPaths(moved);
            RestoreSharedHostFilesFromQuarantine(root, quarantine);
            RestoreHookSnapshots(root, hookSnapshots);
            Directory.CreateDirectory(Path.GetDirectoryName(excludePath)!);
            File.WriteAllText(excludePath, originalExclude);
            if (Directory.Exists(quarantine)) Directory.Delete(quarantine, recursive: true);
            throw;
        }
    }

    private static IReadOnlyList<RemovalItem> BuildRemovalPlan(string root, OverlayManifest manifest)
    {
        var normalized = manifest.ManagedRoots
            .Select(path => OverlayArchive.NormalizeRelativePath(root, path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path.Length)
            .ToArray();
        var directoryRoots = normalized
            .Where(path => Directory.Exists(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)))
                || manifest.ExcludePatterns.Any(pattern => string.Equals(pattern, "/" + path.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        var plan = new List<RemovalItem>();
        foreach (var path in normalized)
        {
            if (directoryRoots.Any(parent => !string.Equals(parent, path, StringComparison.OrdinalIgnoreCase)
                && path.StartsWith(parent.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            var full = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
            var isDirectory = directoryRoots.Contains(path, StringComparer.OrdinalIgnoreCase);
            plan.Add(new RemovalItem(path, full, isDirectory));
        }

        return plan.OrderByDescending(item => item.RelativePath.Length).ToArray();
    }

    private static void PreflightRemovalHooks(string root, IReadOnlyList<string> hookNames)
    {
        foreach (var hookName in hookNames)
        {
            var path = GetGitPath(root, "hooks/" + hookName);
            if (!File.Exists(path) || !File.ReadAllText(path).Contains("ELK_OVERLAY_HOOK", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"overlay-remove-hook-not-owned:{hookName}");
            }
        }
    }

    private static void MoveToQuarantine(string source, string destination, bool directory, List<(string Source, string Quarantine, bool Directory)> moved)
    {
        try
        {
            if (directory)
            {
                if (!Directory.Exists(source)) return;
                Directory.CreateDirectory(destination);
                foreach (var childDirectory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
                {
                    Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, childDirectory)));
                }
                foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(destination, Path.GetRelativePath(source, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    MoveFileWithSharingRetry(file, target);
                    moved.Add((file, target, false));
                }
                foreach (var childDirectory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories).OrderByDescending(path => path.Length))
                {
                    Directory.Delete(childDirectory);
                }
                Directory.Delete(source);
                moved.Add((source, destination, true));
            }
            else
            {
                if (!File.Exists(source)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                MoveFileWithSharingRetry(source, destination);
                moved.Add((source, destination, false));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"overlay-remove-move-failed:path={Path.GetRelativePath(Path.GetDirectoryName(source) ?? source, source)};operation={(directory ? "directory-children-first" : "file")};exception={ex.GetType().Name}", ex);
        }
    }

    private static void MoveFileWithSharingRetry(string source, string destination)
    {
        var delays = new[] { 50, 100, 200, 400, 800, 1600, 3200 };
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                File.Move(source, destination);
                return;
            }
            catch (IOException ex) when (IsSharingViolation(ex) && attempt < delays.Length)
            {
                Thread.Sleep(delays[attempt]);
            }
        }
    }

    private static bool IsSharingViolation(IOException exception)
    {
        var errorCode = exception.HResult & 0xFFFF;
        return errorCode is 32 or 33;
    }

    private static void RestoreMovedPaths(List<(string Source, string Quarantine, bool Directory)> moved)
    {
        foreach (var item in moved.AsEnumerable().Reverse())
        {
            if (item.Directory)
            {
                if (!Directory.Exists(item.Quarantine)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(item.Source)!);
                Directory.Move(item.Quarantine, item.Source);
            }
            else
            {
                if (!File.Exists(item.Quarantine)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(item.Source)!);
                File.Move(item.Quarantine, item.Source);
            }
        }
    }

    private static void RestoreOverlayHooks(string root, IReadOnlyList<string> hookNames)
    {
        foreach (var hookName in hookNames)
        {
            var path = GetGitPath(root, "hooks/" + hookName);
            var priorPath = path + ".elk-prior";
            var baselinePath = GetHookBaselinePath(root, hookName, present: true);
            var absentPath = GetHookBaselinePath(root, hookName, present: false);
            var beforeHash = File.Exists(path) ? Sha256Bytes(File.ReadAllBytes(path)) : "absent";

            if (File.Exists(baselinePath))
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(priorPath)) File.Delete(priorPath);
                File.WriteAllBytes(path, File.ReadAllBytes(baselinePath));
                Console.WriteLine($"OVERLAY_REMOVE_HOOK hook={hookName} state=restored before={beforeHash} after={Sha256Bytes(File.ReadAllBytes(path))}");
            }
            else if (File.Exists(absentPath))
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(priorPath)) File.Delete(priorPath);
                Console.WriteLine($"OVERLAY_REMOVE_HOOK hook={hookName} state=removed-no-prior before={beforeHash} after=absent");
            }
            else if (File.Exists(priorPath))
            {
                if (File.Exists(path)) File.Delete(path);
                File.Move(priorPath, path);
                Console.WriteLine($"OVERLAY_REMOVE_HOOK hook={hookName} state=restored-legacy-prior before={beforeHash} after={Sha256Bytes(File.ReadAllBytes(path))}");
            }
            else
            {
                // A schema-1.0 overlay cannot prove whether an existing ELK wrapper
                // predated this installation. Preserve it rather than silently weakening
                // repository protection; a subsequent install may replace it safely.
                Console.WriteLine($"OVERLAY_REMOVE_HOOK hook={hookName} state=preserved-legacy-wrapper before={beforeHash} after={beforeHash}");
            }
        }
    }

    private static void WriteHookBaselines(string root, IReadOnlyList<HookSnapshot> snapshots)
    {
        var directory = Path.Combine(root, ".engloop-overlay", "hooks");
        Directory.CreateDirectory(directory);
        foreach (var snapshot in snapshots)
        {
            var baselinePath = GetHookBaselinePath(root, snapshot.HookName, present: true);
            var absentPath = GetHookBaselinePath(root, snapshot.HookName, present: false);
            if (File.Exists(baselinePath)) File.Delete(baselinePath);
            if (File.Exists(absentPath)) File.Delete(absentPath);
            if (snapshot.Content is null)
            {
                File.WriteAllText(absentPath, "absent");
            }
            else
            {
                File.WriteAllBytes(baselinePath, snapshot.Content);
            }
        }
    }

    private static string GetHookBaselinePath(string root, string hookName, bool present)
        => Path.Combine(root, ".engloop-overlay", "hooks", hookName + (present ? ".before" : ".absent"));

    private static string Sha256Bytes(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private const string BeginExclude = "# >>> ELK_OVERLAY_MANAGED >>>";
    private const string EndExclude = "# <<< ELK_OVERLAY_MANAGED <<<";

    // Keep the BOM, mixed line endings and unterminated last line of a user's existing file.
    private static string ReadExclude(string path)
        => File.Exists(path) ? new UTF8Encoding(false, true).GetString(File.ReadAllBytes(path)) : string.Empty;

    private static string WithoutExcludeBlock(string text)
    {
        var markers = Regex.Matches(text, @"(?m)^[^\n]*ELK_OVERLAY_MANAGED[^\n]*(?:\n|\z)");
        if (markers.Count == 0) throw new InvalidOperationException("overlay-remove-exclude-block-missing");
        var first = markers[0].Value.TrimEnd('\r', '\n');
        var v2 = first == BeginExclude + " v2";
        if (markers.Count != 2 || (!v2 && first != BeginExclude) || markers[1].Value.TrimEnd('\r', '\n') != EndExclude)
            throw new InvalidOperationException("overlay-exclude-block-malformed");
        var start = markers[0].Index;
        var end = markers[1].Index + markers[1].Length;
        // V2 adds one separator. Do not join two user lines if more rules were appended later.
        if (v2 && start > 0 && (end == text.Length || start == 1 || text[start - 2] == '\n')) start--;
        return text.Remove(start, end - start);
    }

    private static void CaptureSharedHostFilesForRollback(string root, string quarantine)
    {
        foreach (var relative in new[] { ".specify", ".github/agents", ".github/prompts" })
        {
            var source = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(source)) continue;
            CopyDirectory(source, Path.Combine(quarantine, "shared", relative.Replace('/', Path.DirectorySeparatorChar)));
        }
    }

    private static void AssertSharedHostFilesPreserved(string root, string quarantine, OverlayManifest manifest)
    {
        var sharedRoot = Path.Combine(quarantine, "shared");
        if (!Directory.Exists(sharedRoot)) return;
        foreach (var backup in Directory.GetFiles(sharedRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sharedRoot, backup).Replace('\\', '/');
            if (OverlayArchive.IsManagedPath(manifest, relative) || SharedHostPaths.Contains(relative, StringComparer.OrdinalIgnoreCase)) continue;
            var current = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(current) || !File.ReadAllBytes(current).SequenceEqual(File.ReadAllBytes(backup)))
            {
                throw new InvalidOperationException($"overlay-remove-shared-host-file-changed:{relative}");
            }
        }
    }

    private static void RestoreSharedHostFilesFromQuarantine(string root, string quarantine)
    {
        var sharedRoot = Path.Combine(quarantine, "shared");
        if (!Directory.Exists(sharedRoot)) return;
        foreach (var relative in new[] { ".specify", ".github/agents", ".github/prompts" })
        {
            var backup = Path.Combine(sharedRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(backup)) continue;
            var destination = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            if (Directory.Exists(destination)) Directory.Delete(destination, recursive: true);
            CopyDirectory(backup, destination);
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, directory)));
        }
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static int Register(string[] args)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        var directories = GetOptions(args, "--directory");
        var files = GetOptions(args, "--file");
        if (directories.Count == 0 && files.Count == 0)
        {
            return Fail("overlay-register-requires-path");
        }

        var manifestPath = Path.Combine(root, OverlayManifest.ManagedManifestPath.Replace('/', Path.DirectorySeparatorChar));
        var manifestText = File.ReadAllText(manifestPath);
        var manifest = OverlayArchive.ParseManifest(manifestText);
        _ = EnsureProtected(root, manifest, "all");

        var registrations = directories.Select(path => (Path: NormalizeRegisteredPath(root, path), Directory: true))
            .Concat(files.Select(path => (Path: NormalizeRegisteredPath(root, path), Directory: false)))
            .DistinctBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        RejectRegisteredLeakage(root, manifest.BaseRevision, registrations.Select(item => item.Path));
        foreach (var (path, _) in registrations)
        {
            var destination = Path.Combine(root, path);
            if (!OverlayArchive.IsManagedPath(manifest, path) && (File.Exists(destination) || Directory.Exists(destination)))
                throw new InvalidOperationException("overlay-register-path-already-exists:" + path);
        }

        var managedRoots = manifest.ManagedRoots
            .Concat(registrations.Select(item => item.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var excludePatterns = manifest.ExcludePatterns
            .Concat(registrations.Select(item => "/" + item.Path.TrimEnd('/') + (item.Directory ? "/" : string.Empty)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var updated = manifest with
        {
            ManagedRoots = managedRoots,
            ExcludePatterns = excludePatterns,
        };

        var excludePath = GetGitPath(root, "info/exclude");
        var excludeText = ReadExclude(excludePath);
        try
        {
            WriteManifest(root, updated);
            WriteManagedExcludeBlock(excludePath, excludePatterns);
            foreach (var registration in registrations)
            {
                var probe = registration.Directory ? registration.Path.TrimEnd('/') + "/.elk-overlay-probe" : registration.Path;
                var ignored = Run("git", root, ["check-ignore", "-q", "--no-index", "--", probe], throwOnFailure: false).ExitCode == 0;
                if (!ignored)
                {
                    throw new InvalidOperationException($"overlay-register-path-not-ignored:{registration.Path}");
                }
            }
            _ = EnsureProtected(root, updated, "all");
        }
        catch
        {
            File.WriteAllText(manifestPath, manifestText);
            Directory.CreateDirectory(Path.GetDirectoryName(excludePath)!);
            File.WriteAllText(excludePath, excludeText);
            throw;
        }

        Console.WriteLine("OVERLAY_REGISTER_PASS paths=" + string.Join(',', registrations.Select(item => item.Path)));
        return 0;
    }

    private static int Install(string[] args, bool upgrade)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        if (!string.Equals(RequireOption(args, "--mode"), "overlay", StringComparison.Ordinal))
        {
            return Fail("overlay-install-requires-mode-overlay");
        }
        var prior = upgrade ? ReadManifest(root) : null;
        var hostMode = NormalizeHostMode(prior?.HostMode ?? GetOption(args, "--host-mode", "clean"));
        var productId = prior?.ProductId ?? GetOption(args, "--product-id", "engloop-overlay");
        var repositoryId = prior?.RepositoryId ?? GetOption(args, "--repository-id", string.Empty);
        if (string.IsNullOrWhiteSpace(repositoryId))
        {
            repositoryId = DeriveRepositoryIdentity(root);
        }
        var toolVersion = RequireOption(args, "--tool-version");
        var toolNupkg = RequireExistingFile(args, "--tool-nupkg");
        var extensionSource = RequireExistingFile(args, "--extension-archive");
        var sekAssets = Path.GetFullPath(GetOption(args, "--sek-assets", Path.GetDirectoryName(toolNupkg)!));
        var withProcesses = args.Contains("--with-processes", StringComparer.Ordinal);
        if (withProcesses && hostMode != "clean") return Fail("overlay-processes-require-clean-host");

        if (!Regex.IsMatch(productId, "^[a-z0-9][a-z0-9-]{0,63}$"))
        {
            return Fail("overlay-invalid-product-id");
        }
        if (prior is null) PreflightInstall(root, hostMode);
        else
        {
            EnsureVerified(root, prior, "all");
            PreflightRemovalHooks(root, prior.HookNames);
            using var localTools = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, ".config", "dotnet-tools.json")));
            if (localTools.RootElement.GetProperty("tools").GetProperty("engloopkit").GetProperty("version").GetString() != prior.ToolVersion)
                return Fail("overlay-upgrade-installed-version-mismatch");
            if (Version.Parse(toolVersion) <= Version.Parse(prior.ToolVersion))
                return Fail("overlay-upgrade-requires-newer-version");
            foreach (var added in GetManagedRoots(hostMode).Except(prior.ManagedRoots, StringComparer.OrdinalIgnoreCase))
                if (File.Exists(Path.Combine(root, added)) || Directory.Exists(Path.Combine(root, added)))
                    return Fail("overlay-upgrade-conflict:" + added);
        }
        var excludePath = GetGitPath(root, "info/exclude");
        var originalExclude = ReadExclude(excludePath);
        var existingAgentSnapshot = CaptureDirectorySnapshot(root, ".github/agents");
        var existingPromptSnapshot = CaptureDirectorySnapshot(root, ".github/prompts");
        var existingSpecKitSnapshot = CaptureDirectorySnapshot(root, ".specify");
        var trackedSharedHostMetadata = hostMode == "coexist" && HasTrackedSharedHostMetadata(root);
        var hookSnapshots = CaptureHookSnapshots(root);
        var existingSkills = CaptureDirectorySnapshot(root, ".github/skills");
        var upgradeSnapshots = upgrade
            ? new[] { ".engloop-overlay", ".config", ".vscode" }.Select(path => CaptureDirectorySnapshot(root, path)).ToArray()
            : [];
        var patterns = prior is null ? GetExcludePatterns(hostMode) :
            GetExcludePatterns(hostMode).Union(prior.ExcludePatterns, StringComparer.OrdinalIgnoreCase).ToArray();
        try
        {
            WriteManagedExcludeBlock(excludePath, patterns);
            if (prior is not null)
            {
                foreach (var name in new[] { "extension-source", "sek-source" })
                {
                    var cached = Path.Combine(root, ".engloop-overlay", "cache", name);
                    if (Directory.Exists(cached)) Directory.Delete(cached, recursive: true);
                }
                File.Delete(Path.Combine(root, ".engloop-overlay", "cache", "extension.zip"));
                File.Delete(Path.Combine(root, prior.ToolPackageRelativePath));
            }
            var packages = Directory.CreateDirectory(Path.Combine(root, ".engloop-overlay", "packages")).FullName;
            Directory.CreateDirectory(Path.Combine(root, ".engloop-overlay", "cache"));

            var packageDestination = Path.Combine(packages, Path.GetFileName(toolNupkg));
            File.Copy(toolNupkg, packageDestination, overwrite: false);

            var extensionArchive = MaterializeExtensionArchive(root, extensionSource);
            var extensionSourceDirectory = ExtractExtensionSource(root, extensionArchive);
            var extensionManifest = File.ReadAllText(Path.Combine(extensionSourceDirectory, "extension.yml"));
            if (!extensionManifest.Contains("  id: \"engloop\"", StringComparison.Ordinal)
                || !extensionManifest.Contains($"  version: \"{toolVersion}\"", StringComparison.Ordinal))
                throw new InvalidDataException("overlay-extension-identity-mismatch");
            var sekSource = RestorePrivateTools(root, packages, sekAssets, toolVersion);

            if (hostMode == "clean")
            {
                if (upgrade)
                    Run("specify", root, "integration", "upgrade", "copilot", "--integration-options", "--commands --events false");
                else
                    Run("specify", root, "init", "--here", "--force", "--integration", "copilot", "--script", "ps",
                        "--ignore-agent-tools", "--integration-options", "--commands --events false");
                RequireExistingSpecKitHost(root);
                if (withProcesses)
                {
                    foreach (var process in new[] { "bug", "assess" })
                        if (!Directory.Exists(Path.Combine(root, ".specify", "extensions", process)))
                            Run("specify", root, "extension", "add", process);
                }
            }
            foreach (var source in new[] { sekSource, extensionSourceDirectory })
            {
                string[] add = ["extension", "add", source, "--dev"];
                Run("specify", root, upgrade ? [.. add, "--force"] : add);
            }
            WaitForGeneratedSurface(root);
            if (prior is null || hostMode == "coexist")
            {
                AssertSnapshotPreserved(root, WithoutManagedFiles(existingAgentSnapshot, prior));
                AssertSnapshotPreserved(root, WithoutManagedFiles(existingPromptSnapshot, prior));
            }
            AssertSnapshotPreserved(root, existingSkills);
            if (trackedSharedHostMetadata)
            {
                RestoreSharedHostMetadata(root, existingSpecKitSnapshot);
                AssertSharedHostMetadataPreserved(root, existingSpecKitSnapshot);
            }

            if (!upgrade)
            {
                WriteInitialOverlayFiles(root, productId);
                WriteHookBaselines(root, hookSnapshots);
            }
            if (ValidationCommands.ValidateAgentSurfaces(["--root", root, "--command-root", ".specify/extensions/engloop/commands"]) != 0)
                throw new InvalidOperationException("overlay-invalid-installed-agents");
            InstallHook(root, "pre-commit", "staged", hostMode);
            InstallHook(root, "pre-push", "push", hostMode);

            var manifest = CreateCurrentManifest(root, hostMode, productId, repositoryId, toolVersion,
                Path.GetRelativePath(root, packageDestination).Replace('\\', '/'),
                ExtensionIdentity(extensionSource, extensionArchive));
            if (prior is not null)
            {
                var roots = manifest.ManagedRoots.Union(prior.ManagedRoots, StringComparer.OrdinalIgnoreCase).ToArray();
                var files = OverlayArchive.CaptureStableFiles(root, roots, [OverlayManifest.ManagedManifestPath]);
                RejectSecretLikePaths(files);
                manifest = manifest with { ManagedRoots = roots, ExcludePatterns = patterns, Files = files };
            }
            WriteManifest(root, manifest);
            EnsureVerified(root, manifest, "all");
            if (upgrade) WriteInitialRegistry(root);
            Console.WriteLine(upgrade ? "OVERLAY_UPGRADE_PASS" : "OVERLAY_INSTALL_PASS");
            return 0;
        }
        catch
        {
            if (!upgrade) RollbackInstall(root, originalExclude, hostMode);
            else File.WriteAllText(excludePath, originalExclude);
            foreach (var snapshot in upgradeSnapshots.Concat([existingSpecKitSnapshot, existingSkills, existingAgentSnapshot, existingPromptSnapshot]))
            {
                RemoveNewDirectoryFiles(root, snapshot);
                RestoreDirectorySnapshot(root, snapshot);
            }
            RestoreHookSnapshots(root, hookSnapshots);
            throw;
        }
    }

    private static DirectorySnapshot WithoutManagedFiles(DirectorySnapshot snapshot, OverlayManifest? prior)
        => prior is null ? snapshot : snapshot with
        {
            Files = snapshot.Files.Where(file => !OverlayArchive.IsManagedPath(prior, snapshot.RelativeDirectory + "/" + file.Key))
                .ToDictionary(StringComparer.OrdinalIgnoreCase)
        };

    private static int Verify(string[] args)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        var mode = GetOption(args, "--mode", "all");
        var manifest = ReadManifest(root);
        EnsureVerified(root, manifest, mode);
        Console.WriteLine("OVERLAY_VERIFY_PASS");
        return 0;
    }

    private static int Pack(string[] args)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        var output = RequireOption(args, "--output");
        var manifest = ReadManifest(root);
        // Pack is the explicit checkpoint that refreshes the content manifest after
        // legitimate local ELK work. It still proves every current path is local-only
        // and absent from staged/history leakage before writing a portable archive.
        EnsureProtected(root, manifest, "all");

        var fullOutput = Path.GetFullPath(output);
        var relativeOutput = Path.GetRelativePath(root, fullOutput);
        if (!relativeOutput.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !relativeOutput.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal)
            && relativeOutput != "..")
        {
            return Fail("overlay-pack-output-must-be-outside-repository");
        }

        var excluded = new[] { OverlayManifest.ManagedManifestPath };
        var files = OverlayArchive.CaptureStableFiles(root, manifest.ManagedRoots, excluded);
        RejectSecretLikePaths(files);
        var refreshed = manifest with
        {
            // EnsureVerified proves no managed path has entered history since the prior
            // baseline; advancing to the current clean checkout makes later pack/unpack
            // portable across another checkout at this exact working revision.
            BaseRevision = Git(root, "rev-parse", "HEAD").Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Files = files,
        };
        WriteManifest(root, refreshed);
        OverlayArchive.CreateArchive(root, refreshed, fullOutput);
        Console.WriteLine($"OVERLAY_PACK_PASS archive={fullOutput}");
        return 0;
    }

    private static int Unpack(string[] args)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        var input = RequireExistingFile(args, "--input");
        var repositoryId = GetOption(args, "--repository-id", string.Empty);
        if (string.IsNullOrWhiteSpace(repositoryId))
        {
            repositoryId = DeriveRepositoryIdentity(root);
        }
        var manifest = OverlayArchive.ReadAndValidateArchive(input);

        if (!manifest.Files.Any(file => string.Equals(file.RelativePath, ".config/dotnet-tools.json", StringComparison.Ordinal)))
        {
            return Fail("overlay-archive-missing-tool-manifest");
        }
        if (!manifest.Files.Any(file => string.Equals(file.RelativePath, manifest.ToolPackageRelativePath, StringComparison.Ordinal)))
        {
            return Fail("overlay-archive-missing-tool-package");
        }

        if (!string.Equals(manifest.RepositoryId, repositoryId, StringComparison.Ordinal))
        {
            return Fail("overlay-repository-id-mismatch");
        }
        var origin = TryGit(root, "config", "--get", "remote.origin.url");
        if (!string.IsNullOrWhiteSpace(manifest.OriginUrl)
            && !string.Equals(manifest.OriginUrl, origin, StringComparison.Ordinal))
        {
            return Fail("overlay-origin-mismatch");
        }
        var targetRevision = Git(root, "rev-parse", "HEAD").Trim();
        if (!string.Equals(targetRevision, manifest.BaseRevision, StringComparison.Ordinal))
        {
            return Fail("overlay-base-revision-mismatch");
        }

        var hostMode = NormalizeHostMode(manifest.HostMode);
        PreflightInstall(root, hostMode);
        foreach (var managed in manifest.ManagedRoots)
        {
            var destination = Path.Combine(root, NormalizeRegisteredPath(root, managed));
            if (File.Exists(destination) || Directory.Exists(destination)) return Fail("overlay-unpack-collision:" + managed);
        }
        var excludePath = GetGitPath(root, "info/exclude");
        var originalExclude = ReadExclude(excludePath);
        var existingAgentSnapshot = CaptureDirectorySnapshot(root, ".github/agents");
        var existingPromptSnapshot = CaptureDirectorySnapshot(root, ".github/prompts");
        var existingSpecKitSnapshot = CaptureDirectorySnapshot(root, ".specify");
        var hookSnapshots = CaptureHookSnapshots(root);
        try
        {
            WriteManagedExcludeBlock(excludePath, manifest.ExcludePatterns);
            OverlayArchive.ExtractArchive(input, root, manifest);
            WriteHookBaselines(root, hookSnapshots);
            if (hostMode == "coexist")
            {
                RequireExistingSpecKitHost(root);
                var sourceDirectory = Path.Combine(root, ".engloop-overlay", "cache", "extension-source");
                if (!Directory.Exists(sourceDirectory))
                {
                    throw new InvalidOperationException("overlay-archive-missing-extension-source");
                }
                if (!HasTrackedSharedHostMetadata(root))
                {
                    var sek = Path.Combine(root, ".engloop-overlay", "cache", "sek-source");
                    if (Directory.Exists(sek)) Run("specify", root, "extension", "add", sek, "--dev", "--force");
                    Run("specify", root, "extension", "add", sourceDirectory, "--dev", "--force");
                }
                WaitForGeneratedSurface(root);
                AssertSnapshotPreserved(root, existingAgentSnapshot);
                AssertSnapshotPreserved(root, existingPromptSnapshot);
            }
            InstallHook(root, "pre-commit", "staged", hostMode);
            InstallHook(root, "pre-push", "push", hostMode);

            var packageDirectory = Path.GetDirectoryName(Path.Combine(root, manifest.ToolPackageRelativePath))!;
            RestorePackagedTools(root, packageDirectory, manifest.ToolVersion);
            // The target checkout may have different predecessor hooks.
            var baselines = OverlayArchive.CaptureFiles(root, [".engloop-overlay/hooks"]);
            manifest = manifest with { Files = manifest.Files.Where(file =>
                    !file.RelativePath.StartsWith(".engloop-overlay/hooks/", StringComparison.Ordinal))
                .Concat(baselines).OrderBy(file => file.RelativePath, StringComparer.Ordinal).ToArray() };
            WriteManifest(root, manifest);
            EnsureVerified(root, manifest, "all");
            Console.WriteLine("OVERLAY_UNPACK_PASS");
            return 0;
        }
        catch
        {
            RollbackInstall(root, originalExclude, hostMode);
            foreach (var registered in manifest.ManagedRoots.Except(GetManagedRoots(hostMode), StringComparer.OrdinalIgnoreCase))
            {
                var path = Path.Combine(root, registered);
                if (File.Exists(path)) File.Delete(path);
                if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
            }
            RemoveNewDirectoryFiles(root, existingSpecKitSnapshot);
            RestoreDirectorySnapshot(root, existingAgentSnapshot);
            RestoreDirectorySnapshot(root, existingPromptSnapshot);
            RestoreDirectorySnapshot(root, existingSpecKitSnapshot);
            RestoreHookSnapshots(root, hookSnapshots);
            throw;
        }
    }

    private static int Status(string[] args)
    {
        var root = RequireGitRoot(GetOption(args, "--root", "."));
        var manifest = ReadManifest(root);
        Console.WriteLine(JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }

    private static OverlayManifest CreateCurrentManifest(
        string root,
        string hostMode,
        string productId,
        string repositoryId,
        string toolVersion,
        string toolPackageRelativePath,
        string extensionIdentity)
    {
        var files = OverlayArchive.CaptureStableFiles(root, GetManagedRoots(hostMode), [OverlayManifest.ManagedManifestPath]);
        RejectSecretLikePaths(files);
        return new OverlayManifest(
            OverlayManifest.CurrentSchemaVersion,
            productId,
            repositoryId,
            TryGit(root, "config", "--get", "remote.origin.url"),
            Git(root, "rev-parse", "HEAD").Trim(),
            DateTimeOffset.UtcNow,
            GetManagedRoots(hostMode),
            GetExcludePatterns(hostMode),
            HookNames,
            toolVersion,
            toolPackageRelativePath,
            extensionIdentity,
            files,
            hostMode);
    }

    private static void EnsureVerified(string root, OverlayManifest manifest, string mode)
    {
        _ = EnsureProtected(root, manifest, mode);
        if (mode == "all")
        {
            var currentSnapshot = OverlayArchive.CaptureStableFiles(root, manifest.Files.Select(file => file.RelativePath));
            if (!SameFiles(manifest.Files, currentSnapshot))
            {
                throw new InvalidOperationException("overlay-manifest-file-mismatch");
            }
        }
    }

    private static IReadOnlyList<OverlayFile> EnsureProtected(string root, OverlayManifest manifest, string mode)
    {
        if (mode is not ("all" or "staged" or "push"))
        {
            throw new InvalidOperationException("overlay-invalid-verify-mode");
        }

        var currentFiles = OverlayArchive.CaptureStableFiles(root, manifest.ManagedRoots, [OverlayManifest.ManagedManifestPath]);
        if (!currentFiles.Any(file => string.Equals(file.RelativePath, ".config/dotnet-tools.json", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("overlay-local-tool-manifest-missing");
        }
        if (!currentFiles.Any(file => string.Equals(file.RelativePath, manifest.ToolPackageRelativePath, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("overlay-local-tool-package-missing");
        }

        if (mode is "staged" or "all")
        {
            var staged = Git(root, "diff", "--cached", "--name-only", "--no-renames", "-z").Split('\0', StringSplitOptions.RemoveEmptyEntries);
            foreach (var path in staged)
            {
                if (OverlayArchive.IsManagedPath(manifest, path))
                {
                    throw new InvalidOperationException($"overlay-managed-path-staged:{path}");
                }
            }
        }

        if (mode is "push" or "all")
        {
            var baseExists = Run("git", root, ["cat-file", "-e", manifest.BaseRevision + "^{commit}"], throwOnFailure: false).ExitCode == 0;
            if (!baseExists)
            {
                throw new InvalidOperationException("overlay-base-revision-not-found");
            }

            var history = GetHistoryPaths(root, manifest.BaseRevision);
            foreach (var path in history)
            {
                if (OverlayArchive.IsManagedPath(manifest, path))
                {
                    throw new InvalidOperationException($"overlay-managed-path-in-history:{path}");
                }
            }
        }

        var trackedPaths = Git(root, "ls-files", "-z").Split('\0', StringSplitOptions.RemoveEmptyEntries);
        foreach (var tracked in trackedPaths)
        {
            if (OverlayArchive.IsManagedPath(manifest, tracked))
            {
                throw new InvalidOperationException($"overlay-managed-path-tracked:{tracked}");
            }
        }

        var probes = manifest.ManagedRoots.ToDictionary(path => path, path =>
            manifest.ExcludePatterns.Contains("/" + path.TrimEnd('/') + "/", StringComparer.OrdinalIgnoreCase)
                ? path.TrimEnd('/') + "/.elk-overlay-probe" : path);
        var paths = probes.Values.Concat(currentFiles.Select(file => file.RelativePath)).Distinct(StringComparer.Ordinal);
        var check = Run("git", root, ["check-ignore", "--no-index", "-z", "--stdin"], false, string.Join('\0', paths) + '\0');
        if (check.ExitCode > 1) throw new InvalidOperationException("overlay-check-ignore-failed:" + check.StandardError);
        var ignored = check.StandardOutput.Split('\0', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        foreach (var (managedRoot, probe) in probes)
            if (!ignored.Contains(probe)) throw new InvalidOperationException($"overlay-managed-root-not-ignored:{managedRoot}");
        foreach (var file in currentFiles)
            if (!ignored.Contains(file.RelativePath)) throw new InvalidOperationException($"overlay-managed-path-not-ignored:{file.RelativePath}");

        return currentFiles;
    }

    private static void PreflightInstall(string root, string hostMode)
    {
        foreach (var hook in HookNames)
            if (File.Exists(GetGitPath(root, "hooks/" + hook) + ".elk-prior"))
                throw new InvalidOperationException($"overlay-hook-chain-conflict:{hook}");
        var trackedPaths = Git(root, "ls-files", "-z").Split('\0', StringSplitOptions.RemoveEmptyEntries);
        foreach (var managedRoot in GetManagedRoots(hostMode))
        {
            var full = Path.Combine(root, managedRoot.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(full) || Directory.Exists(full))
            {
                throw new InvalidOperationException($"overlay-install-conflict:{managedRoot}");
            }

            if (trackedPaths.Any(path => path.Equals(managedRoot, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(managedRoot + "/", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"overlay-install-tracked-conflict:{managedRoot}");
            }
        }

        if (hostMode == "coexist")
        {
            RequireExistingSpecKitHost(root);
        }
        else
        {
            foreach (var hook in HookNames)
            {
                var path = GetGitPath(root, "hooks/" + hook);
                if (File.Exists(path) && !File.ReadAllText(path).Contains("ELK_OVERLAY_HOOK", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"overlay-hook-conflict:{hook}");
                }
            }
        }
    }

    private static void RequireExistingSpecKitHost(string root)
    {
        var hostRoot = Path.Combine(root, ".specify");
        if (!Directory.Exists(hostRoot))
        {
            throw new InvalidOperationException("overlay-coexist-requires-spec-kit-host");
        }
        var path = Path.Combine(hostRoot, "integration.json");
        if (!File.Exists(path)) throw new InvalidOperationException("overlay-copilot-integration-missing");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var host = json.RootElement;
        if (!host.TryGetProperty("default_integration", out var current) || current.GetString() != "copilot"
            || !host.TryGetProperty("integration_settings", out var integrations)
            || !integrations.TryGetProperty("copilot", out var copilot)
            || !copilot.TryGetProperty("invoke_separator", out var separator) || separator.GetString() != ".")
            throw new InvalidOperationException("overlay-requires-copilot-commands-layout: select --commands before installation");
    }

    private static bool HasTrackedSharedHostMetadata(string root)
        => SharedHostPaths.Any(path => !string.IsNullOrWhiteSpace(Git(root, "ls-files", "--", path).Trim()));

    private static void RestoreSharedHostMetadata(string root, DirectorySnapshot snapshot)
    {
        foreach (var sharedPath in SharedHostPaths)
        {
            var relative = sharedPath[".specify/".Length..];
            var path = Path.Combine(root, sharedPath.Replace('/', Path.DirectorySeparatorChar));
            if (snapshot.Files.TryGetValue(relative, out var content))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var temporary = path + ".elk-restore-" + Guid.NewGuid().ToString("N");
                try
                {
                    File.WriteAllBytes(temporary, content);
                    File.Move(temporary, path, overwrite: true);
                }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void AssertSharedHostMetadataPreserved(string root, DirectorySnapshot snapshot)
    {
        foreach (var sharedPath in SharedHostPaths)
        {
            var relative = sharedPath[".specify/".Length..];
            var path = Path.Combine(root, sharedPath.Replace('/', Path.DirectorySeparatorChar));
            var expected = snapshot.Files.TryGetValue(relative, out var content) ? content : null;
            var actual = File.Exists(path) ? File.ReadAllBytes(path) : null;
            if ((expected is null) != (actual is null)
                || (expected is not null && actual is not null && !actual.SequenceEqual(expected)))
            {
                throw new InvalidOperationException($"overlay-shared-host-metadata-changed:{sharedPath}");
            }
        }
    }

    private static void WriteOverlayExcludes(string excludePath, string hostMode)
        => WriteManagedExcludeBlock(excludePath, GetExcludePatterns(hostMode));

    private static void WriteManagedExcludeBlock(string excludePath, IReadOnlyList<string> patterns)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(excludePath)!);
        var existing = ReadExclude(excludePath);
        if (existing.Contains("ELK_OVERLAY_MANAGED", StringComparison.Ordinal)) existing = WithoutExcludeBlock(existing);
        var entries = string.Join('\n', patterns.Distinct(StringComparer.OrdinalIgnoreCase));
        File.WriteAllText(excludePath, $"{existing}\n{BeginExclude} v2\n{entries}\n{EndExclude}\n");
    }

    private static string NormalizeRegisteredPath(string root, string path)
    {
        // Windows may drop trailing spaces and dots while resolving a full path.
        if (path.IndexOfAny(['\r', '\n', '*', '?', '[', ']']) >= 0
            || path.Replace('\\', '/').Split('/').Any(part => part.EndsWith(' ') || part.EndsWith('.')))
            throw new InvalidOperationException("overlay-register-requires-literal-path");
        var normalized = OverlayArchive.NormalizeRelativePath(root, path);
        if (string.Equals(normalized, ".git", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith(".git/", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("overlay-register-git-path-forbidden");
        }
        return normalized;
    }

    private static void RejectRegisteredLeakage(string root, string baseRevision, IEnumerable<string> registeredPaths)
    {
        var probe = new OverlayManifest(
            OverlayManifest.CurrentSchemaVersion, "registration-probe", "registration-probe", null,
            baseRevision, DateTimeOffset.UtcNow, registeredPaths.ToArray(), [], [], "registration-probe",
            registeredPaths.First(), "registration-probe", []);

        var tracked = Git(root, "ls-files", "-z").Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var history = GetHistoryPaths(root, baseRevision);
        foreach (var path in tracked)
        {
            if (OverlayArchive.IsManagedPath(probe, path)) throw new InvalidOperationException($"overlay-register-path-tracked:{path}");
        }
        foreach (var path in history)
        {
            if (OverlayArchive.IsManagedPath(probe, path)) throw new InvalidOperationException($"overlay-register-path-in-history:{path}");
        }
    }

    private static void InstallHook(string root, string hookName, string mode, string hostMode)
    {
        var path = GetGitPath(root, "hooks/" + hookName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var priorPath = path + ".elk-prior";
        if (File.Exists(path) && !File.ReadAllText(path).Contains("ELK_OVERLAY_HOOK", StringComparison.Ordinal))
        {
            if (hostMode != "coexist")
            {
                throw new InvalidOperationException($"overlay-hook-conflict:{hookName}");
            }
            if (File.Exists(priorPath))
            {
                throw new InvalidOperationException($"overlay-hook-chain-conflict:{hookName}");
            }
            File.Move(path, priorPath);
        }

        var priorInvocation = File.Exists(priorPath)
            ? (mode == "push" ? "printf '%s' \"$updates\" | " : "") + "\"$(dirname \"$0\")/" + Path.GetFileName(priorPath) + "\" \"$@\""
            : "";
        var guard = mode == "staged" ? """
    changed=$(git diff --cached --name-only --no-renames --diff-filter=ACMT -- "$@")
    if [ -n "$changed" ]; then
        printf 'overlay-managed-path-staged:%s\n' "$changed" >&2
        exit 1
    fi
""" : $$"""
    while read -r local_ref new remote_ref old; do
        case "$new" in ''|0000000000000000000000000000000000000000) continue ;; esac
        base={{Git(root, "rev-parse", "HEAD").Trim()}}
        if git cat-file -e "$old^{commit}" 2>/dev/null; then
            leak=$(git rev-list -1 --full-history "$new" "^$old" "^$base" -- "$@")
        else
            leak=$(git rev-list -1 --full-history "$new" "^$base" -- "$@")
        fi
        if [ -n "$leak" ]; then
            printf 'overlay-managed-path-in-history:%s\n' "$leak" >&2
            exit 1
        fi
    done
""";
        var runGuard = mode == "push" ? """
updates=$(cat; printf .)
updates=${updates%.}
printf '%s' "$updates" | check_overlay
""" : "check_overlay";
        var content = $$"""
#!/bin/sh
# ELK_OVERLAY_HOOK
set -eu
check_overlay() {
    set --
    state=before
    while IFS= read -r entry; do
        case "$entry" in
            '{{BeginExclude}} v2') [ "$state" = before ] || { state=invalid; break; }; state=inside ;;
            '{{EndExclude}}') [ "$state" = inside ] || { state=invalid; break; }; state=after ;;
            /.specify/extensions/.registry|/.specify/extensions.yml) continue ;;
            /*) if [ "$state" = inside ]; then
                    entry=${entry#/}
                    set -- "$@" ":(top,literal,icase)${entry%/}"
                fi ;;
        esac
    done < "$(git rev-parse --git-path info/exclude)"
    if [ "$state" != after ] || [ "$#" -eq 0 ]; then echo 'overlay-exclude-block-malformed' >&2; exit 1; fi
{{guard}}
}
{{runGuard}}
{{priorInvocation}}

""";
        File.WriteAllText(path, content.ReplaceLineEndings("\n"));
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static DirectorySnapshot CaptureDirectorySnapshot(string root, string relativeDirectory)
    {
        var full = Path.Combine(root, relativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var directories = new HashSet<string>(StringComparer.Ordinal);
        if (Directory.Exists(full))
        {
            directories.Add(".");
            foreach (var child in Directory.EnumerateDirectories(full, "*", SearchOption.AllDirectories))
                directories.Add(Path.GetRelativePath(full, child));
            foreach (var file in Directory.GetFiles(full, "*", SearchOption.AllDirectories))
            {
                files[Path.GetRelativePath(full, file).Replace('\\', '/')] = File.ReadAllBytes(file);
            }
        }
        return new DirectorySnapshot(relativeDirectory, files, directories);
    }

    private static void AssertSnapshotPreserved(string root, DirectorySnapshot snapshot)
    {
        var full = Path.Combine(root, snapshot.RelativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        foreach (var (relative, expected) in snapshot.Files)
        {
            var path = Path.Combine(full, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(expected))
            {
                throw new InvalidOperationException($"overlay-shared-host-file-changed:{snapshot.RelativeDirectory}/{relative}");
            }
        }
    }

    private static void RestoreDirectorySnapshot(string root, DirectorySnapshot snapshot)
    {
        var full = Path.Combine(root, snapshot.RelativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        foreach (var relative in snapshot.Directories)
            Directory.CreateDirectory(Path.Combine(full, relative));
        foreach (var (relative, content) in snapshot.Files)
        {
            var path = Path.Combine(full, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, content);
        }
    }

    private static void RemoveNewDirectoryFiles(string root, DirectorySnapshot snapshot)
    {
        var full = Path.Combine(root, snapshot.RelativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(full)) return;
        foreach (var path in Directory.GetFiles(full, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(full, path).Replace('\\', '/');
            if (!snapshot.Files.ContainsKey(relative))
            {
                File.Delete(path);
            }
        }
        // An empty extension directory left by a failed upgrade looks installed on retry.
        foreach (var directory in Directory.GetDirectories(full, "*", SearchOption.AllDirectories)
                     .OrderByDescending(path => path.Length).Append(full))
        {
            if (!snapshot.Directories.Contains(Path.GetRelativePath(full, directory)) && !Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }
    }

    private static IReadOnlyList<HookSnapshot> CaptureHookSnapshots(string root)
        => HookNames.Select(hook =>
        {
            var path = GetGitPath(root, "hooks/" + hook);
            var priorPath = path + ".elk-prior";
            return new HookSnapshot(
                hook,
                File.Exists(path) ? File.ReadAllBytes(path) : null,
                File.Exists(priorPath) ? File.ReadAllBytes(priorPath) : null);
        }).ToArray();

    private static void RestoreHookSnapshots(string root, IReadOnlyList<HookSnapshot> snapshots)
    {
        foreach (var snapshot in snapshots)
        {
            var path = GetGitPath(root, "hooks/" + snapshot.HookName);
            var priorPath = path + ".elk-prior";
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(priorPath)) File.Delete(priorPath);
            if (snapshot.Content is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, snapshot.Content);
            }
            if (snapshot.PriorContent is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(priorPath)!);
                File.WriteAllBytes(priorPath, snapshot.PriorContent);
            }
        }
    }

    private static string MaterializeExtensionArchive(string root, string source)
    {
        var destination = Path.Combine(root, ".engloop-overlay", "cache", "extension.zip");
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(source, destination, overwrite: false);
        return destination;
    }

    private static string ExtractExtensionSource(string root, string archivePath)
    {
        var destination = Path.Combine(root, ".engloop-overlay", "cache", "extension-source");
        if (Directory.Exists(destination))
        {
            throw new InvalidOperationException("overlay-extension-extraction-conflict");
        }
        Directory.CreateDirectory(destination);
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
            {
                continue;
            }
            var relative = OverlayArchive.NormalizeRelativePath(destination, entry.FullName);
            var path = Path.Combine(destination, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var input = entry.Open();
            using var output = File.Create(path);
            input.CopyTo(output);
        }

        var manifests = Directory.GetFiles(destination, "extension.yml", SearchOption.AllDirectories);
        if (manifests.Length != 1)
        {
            throw new InvalidDataException("overlay-extension-archive-must-contain-one-extension-manifest");
        }
        return Path.GetDirectoryName(manifests[0])!;
    }

    private static string RestorePrivateTools(string root, string packages, string sekAssets, string version)
    {
        using var resource = typeof(OverlayCommands).Assembly.GetManifestResourceStream("sek-release.json")!;
        using var release = JsonDocument.Parse(resource);
        var artifacts = release.RootElement.GetProperty("artifacts");
        foreach (var asset in artifacts.EnumerateObject())
        {
            var name = asset.Value.GetProperty("name").GetString()!;
            var path = Path.Combine(packages, name);
            var source = Path.Combine(sekAssets, name);
            if (!PathEquals(source, path)) File.Copy(source, path, overwrite: true);
            if (OverlayArchive.Sha256File(path) != asset.Value.GetProperty("sha256").GetString())
                throw new InvalidDataException("overlay-sek-digest-mismatch:" + name);
        }

        var sek = release.RootElement.GetProperty("version").GetString();
        var manifest = new
        {
            version = 1, isRoot = true,
            tools = new Dictionary<string, object>
            {
                ["engloopkit"] = new { version, commands = new[] { "engloopkit" } },
                ["specexplorerkit.tool"] = new { version = sek, commands = new[] { "sek" } },
            },
        };
        Directory.CreateDirectory(Path.Combine(root, ".config"));
        var pathToManifest = Path.Combine(root, ".config", "dotnet-tools.json");
        File.WriteAllText(pathToManifest, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        var config = Path.Combine(packages, "NuGet.Config");
        File.WriteAllText(config, """<configuration><packageSources><clear/><add key="overlay" value="."/></packageSources></configuration>""");
        RestorePackagedTools(root, packages, version);
        var sekSource = Path.Combine(root, ".engloop-overlay", "cache", "sek-source");
        ZipFile.ExtractToDirectory(Path.Combine(packages, artifacts.GetProperty("extension").GetProperty("name").GetString()!), sekSource);
        return sekSource;
    }

    private static void RestorePackagedTools(string root, string packages, string version)
    {
        var config = Path.Combine(packages, "NuGet.Config");
        var pathToManifest = Path.Combine(root, ".config", "dotnet-tools.json");
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(pathToManifest));
        if (!manifest.RootElement.GetProperty("tools").TryGetProperty("specexplorerkit.tool", out var sekTool))
        {
            // Archives made before 1.21 contain only the original ELK tool.
            Run("dotnet", root, "tool", "restore", "--add-source", packages);
            return;
        }
        Run("dotnet", root, "tool", "restore", "--tool-manifest", pathToManifest, "--configfile", config);
        var sek = sekTool.GetProperty("version").GetString()!;
        var cache = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        foreach (var (id, pinnedVersion) in new[] { ("engloopkit", version), ("specexplorerkit.tool", sek) })
        {
            var name = $"{id}.{pinnedVersion}.nupkg";
            var packaged = Directory.GetFiles(packages).Single(path => Path.GetFileName(path).Equals(name, StringComparison.OrdinalIgnoreCase));
            var restored = Path.Combine(cache, id, pinnedVersion, name);
            if (!File.Exists(restored) || OverlayArchive.Sha256File(restored) != OverlayArchive.Sha256File(packaged))
                throw new InvalidOperationException("overlay-tool-cache-mismatch:" + id);
        }
    }

    private static void WriteInitialOverlayFiles(string root, string productId)
    {
        File.WriteAllText(Path.Combine(root, "NORTHSTAR.md"), "# Northstar\n\n- **Status:** overlay-local draft\n- **Product ID:** " + productId + "\n\nUse `/speckit.engloop.01-northstar` to establish evidence-backed direction.\n");
        File.WriteAllText(Path.Combine(root, "LEARNINGS.md"), "# Learnings\n\n- **Status:** overlay-local draft\n\nUse `/speckit.engloop.42-learnings-pyramid` after accepted source learnings exist.\n");

        var config = new
        {
            schemaVersion = "2.0",
            productId,
            artifactRoot = ".engloop",
            transientOutputRoot = ".engloop/out",
            northstarPath = "NORTHSTAR.md",
            validatorCommand = new[] { "dotnet", "tool", "run", "engloopkit", "--" },
            moduleDiscoveryCommand = new[] { "engloopkit", "overlay", "configuration-required", "module-discovery" },
            architectureCommand = new[] { "engloopkit", "overlay", "configuration-required", "architecture" },
            regressionCommand = new[] { "engloopkit", "overlay", "configuration-required", "regression" },
            coverageInputs = new Dictionary<string, string> { ["status"] = "configuration-required" },
            testRunway = new
            {
                status = "unproven",
                framework = (string?)null,
                terseCommand = (string[]?)null,
                boundaryTest = (string?)null,
                generatedDestination = (string?)null,
                evidenceDigest = (string?)null,
                provenAtRevision = (string?)null,
            },
            moduleInventory = Array.Empty<object>(),
            overlayMode = true,
        };
        Directory.CreateDirectory(Path.Combine(root, ".engloop"));
        File.WriteAllText(Path.Combine(root, ".engloop", "config.json"), JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
        WriteInitialRegistry(root);
    }

    private static void WriteInitialRegistry(string root)
    {
        var registry = Path.Combine(root, ".engloop", "numbering-registry.md");
        if (File.Exists(registry)) return;
        var globalIds = NumberingRegistry.Prefixes.Except(["MIT", "LEARN", "RPI"]);
        File.WriteAllText(registry,
            "# Numbering registry\n\nReserve the next unused ID by advancing its counter before creation.\n\n" +
            "| Type | Next number |\n|---|---|\n" + string.Concat(globalIds.Select(prefix => $"| {prefix} | 001 |\n")));
    }

    private static void WaitForGeneratedSurface(string root)
    {
        const int attempts = 20;
        const int delayMilliseconds = 150;
        var expectedAgents = ValidationCommands.ExpectedIds.Select(id => id + ".agent.md").OrderBy(name => name, StringComparer.Ordinal).ToArray();
        var expectedPrompts = ValidationCommands.ExpectedIds.Select(id => id + ".prompt.md").OrderBy(name => name, StringComparer.Ordinal).ToArray();
        var actualAgentCount = 0;
        var actualPromptCount = 0;
        IReadOnlyDictionary<string, string>? prior = null;
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var agentsDirectory = Path.Combine(root, ".github", "agents");
            var promptsDirectory = Path.Combine(root, ".github", "prompts");
            var agents = Directory.Exists(agentsDirectory)
                ? Directory.GetFiles(agentsDirectory, "speckit.engloop.*.agent.md", SearchOption.TopDirectoryOnly)
                : [];
            var prompts = Directory.Exists(promptsDirectory)
                ? Directory.GetFiles(promptsDirectory, "speckit.engloop.*.prompt.md", SearchOption.TopDirectoryOnly)
                : [];

            var actualAgents = agents.Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            var actualPrompts = prompts.Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            actualAgentCount = actualAgents.Length;
            actualPromptCount = actualPrompts.Length;

            if (actualAgents.SequenceEqual(expectedAgents, StringComparer.Ordinal)
                && actualPrompts.SequenceEqual(expectedPrompts, StringComparer.Ordinal))
            {
                var snapshot = agents.Concat(prompts)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .ToDictionary(
                        path => Path.GetRelativePath(root, path).Replace('\\', '/'),
                        path => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),
                        StringComparer.Ordinal);
                if (snapshot.Values.All(hash => !string.Equals(hash, EmptySha256, StringComparison.Ordinal))
                    && prior is not null
                    && prior.Count == snapshot.Count
                    && prior.All(pair => snapshot.TryGetValue(pair.Key, out var current) && current == pair.Value))
                {
                    return;
                }
                prior = snapshot;
            }

            Thread.Sleep(delayMilliseconds);
        }

        throw new InvalidOperationException(
            $"overlay-generated-agent-surface-did-not-stabilize: agents={actualAgentCount}/{expectedAgents.Length}, prompts={actualPromptCount}/{expectedPrompts.Length}");
    }

    private static void WriteManifest(string root, OverlayManifest manifest)
    {
        var path = Path.Combine(root, OverlayManifest.ManagedManifestPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, OverlayArchive.SerializeManifest(manifest));
    }

    private static OverlayManifest ReadManifest(string root)
    {
        var path = Path.Combine(root, OverlayManifest.ManagedManifestPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("overlay-manifest-missing", path);
        }
        return OverlayArchive.ParseManifest(File.ReadAllText(path));
    }

    private static void RollbackInstall(string root, string originalExclude, string hostMode)
    {
        foreach (var managed in GetManagedRoots(hostMode).OrderByDescending(path => path.Length))
        {
            var path = Path.Combine(root, managed.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(path)) File.Delete(path);
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        var excludePath = GetGitPath(root, "info/exclude");
        File.WriteAllText(excludePath, originalExclude);
        foreach (var hook in HookNames)
        {
            var hookPath = GetGitPath(root, "hooks/" + hook);
            if (File.Exists(hookPath) && File.ReadAllText(hookPath).Contains("ELK_OVERLAY_HOOK", StringComparison.Ordinal))
            {
                File.Delete(hookPath);
            }
        }
    }

    private static void RejectSecretLikePaths(IEnumerable<OverlayFile> files)
    {
        var secret = new System.Text.RegularExpressions.Regex(
            @"(^|/)(\.env(?:\..*)?|.*\.(pem|key|pfx|p12)|(?:.*[-_.])?(credential|credentials|secret|secrets)(?:[-_.].*)?|(?:.*[-_.])?(token|tokens)(?:\.(json|ya?ml|txt|config|cfg|xml|ini|env)|$))$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (var file in files)
        {
            if (secret.IsMatch(file.RelativePath))
            {
                throw new InvalidOperationException($"overlay-secret-like-path-forbidden:{file.RelativePath}");
            }
        }
    }

    private static string ExtensionIdentity(string source, string archive)
        => source + "#sha256=" + OverlayArchive.Sha256File(archive);

    private static bool SameFiles(IReadOnlyList<OverlayFile> expected, IReadOnlyList<OverlayFile> actual)
        => expected.Count == actual.Count
           && expected.Zip(actual).All(pair => string.Equals(pair.First.RelativePath, pair.Second.RelativePath, StringComparison.Ordinal)
               && pair.First.Length == pair.Second.Length
               && string.Equals(pair.First.Sha256, pair.Second.Sha256, StringComparison.OrdinalIgnoreCase));

    private static readonly string EmptySha256 = Convert.ToHexString(SHA256.HashData(Array.Empty<byte>())).ToLowerInvariant();

    private static string RequireGitRoot(string root)
    {
        var selected = Path.GetFullPath(root);
        var gitRoot = Git(selected, "rev-parse", "--show-toplevel").Trim();
        if (!PathEquals(selected, gitRoot))
        {
            throw new InvalidOperationException("overlay-root-must-be-selected-git-root");
        }
        if (!PathEquals(GetGitPath(gitRoot, "hooks"), Path.Combine(gitRoot, ".git", "hooks")))
            throw new InvalidOperationException("overlay-requires-repository-local-hooks");
        return gitRoot;
    }

    private static string GetGitPath(string root, string path)
    {
        var result = Git(root, "rev-parse", "--git-path", path).Trim();
        return Path.GetFullPath(result, root);
    }

    private static string Git(string workingDirectory, params string[] args)
    {
        var result = Run("git", workingDirectory, args);
        return result.StandardOutput;
    }

    private static string[] GetHistoryPaths(string root, string baseRevision)
        => Git(root, "log", "--format=", "--name-only", "--no-renames", "-z", baseRevision + "..HEAD")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static string? TryGit(string workingDirectory, params string[] args)
    {
        var result = Run("git", workingDirectory, args, throwOnFailure: false);
        return result.ExitCode == 0 ? result.StandardOutput.Trim() : null;
    }

    private static string DeriveRepositoryIdentity(string root)
    {
        var origin = TryGit(root, "config", "--get", "remote.origin.url");
        if (!string.IsNullOrWhiteSpace(origin))
        {
            return "origin-" + Sha256Text(origin);
        }

        var rootCommit = TryGit(root, "rev-list", "--max-parents=0", "HEAD")
            ?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SingleOrDefault();
        if (!string.IsNullOrWhiteSpace(rootCommit))
        {
            return "history-" + Sha256Text(rootCommit);
        }

        throw new InvalidOperationException("overlay-repository-identity-unavailable");
    }

    private static string Sha256Text(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static ProcessResult Run(string fileName, string workingDirectory, params string[] arguments)
        => Run(fileName, workingDirectory, arguments, throwOnFailure: true);

    private static ProcessResult Run(string fileName, string workingDirectory, string[] arguments, bool throwOnFailure, string? input = null)
    {
        var start = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = input is not null,
            StandardOutputEncoding = Encoding.UTF8,
            StandardInputEncoding = input is null ? null : new UTF8Encoding(false),
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"overlay-process-start-failed:{fileName}");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (input is not null)
        {
            process.StandardInput.Write(input);
            process.StandardInput.Close();
        }
        process.WaitForExit();
        var stdout = output.GetAwaiter().GetResult();
        var stderr = error.GetAwaiter().GetResult();
        var result = new ProcessResult(process.ExitCode, stdout, stderr);
        if (throwOnFailure && result.ExitCode != 0)
        {
            var reason = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
            throw new InvalidOperationException($"overlay-command-failed:{fileName}:{result.ExitCode}:{reason.Trim()}");
        }
        return result;
    }

    private static string GetOption(string[] args, string name, string defaultValue)
    {
        var index = Array.FindIndex(args, value => string.Equals(value, name, StringComparison.Ordinal));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : defaultValue;
    }

    private static IReadOnlyList<string> GetOptions(string[] args, string name)
    {
        var values = new List<string>();
        for (var index = 0; index < args.Length; index++)
        {
            if (!string.Equals(args[index], name, StringComparison.Ordinal)) continue;
            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"overlay-missing-option:{name}");
            }
            values.Add(args[++index]);
        }
        return values;
    }

    private static string RequireOption(string[] args, string name)
    {
        var value = GetOption(args, name, string.Empty);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"overlay-missing-option:{name}");
        }
        return value;
    }

    private static string RequireExistingFile(string[] args, string name)
    {
        var path = Path.GetFullPath(RequireOption(args, name));
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"overlay-missing-file:{name}", path);
        }
        return path;
    }

    private static bool PathEquals(string left, string right)
        => string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

    private static int Fail(string reason)
    {
        LastError = reason;
        Console.Error.WriteLine(reason);
        return 1;
    }

    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}
