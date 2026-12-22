using System.IO.Compression;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using EngLoopKit.Components.Overlay;
using EngLoopKit.Tool;
using Xunit;

namespace EngLoopKit.Tests;

/// <summary>
/// Direct deterministic tests for private overlay transaction helpers. These isolate
/// archive/source/exclude/hook safety logic without a UI or a consumer repository.
/// </summary>
public sealed class OverlayCommandPrivateTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "elk-overlay-private-" + Guid.NewGuid().ToString("N"));

    public OverlayCommandPrivateTests()
    {
        Directory.CreateDirectory(_root);
        RunGit("init");
        RunGit("config", "user.email", "overlay@example.invalid");
        RunGit("config", "user.name", "Overlay Private Test");
        File.WriteAllText(Path.Combine(_root, "README.md"), "# root");
        RunGit("add", "README.md");
        RunGit("commit", "-m", "initial");
    }

    [Fact]
    public void ExtensionMaterialization_acceptsExplicitLocalArchive()
    {
        var input = Path.Combine(_root, "input.zip");
        File.WriteAllText(input, "archive");
        var copied = Invoke<string>("MaterializeExtensionArchive", _root, input);
        Assert.Equal(Path.Combine(_root, ".engloop-overlay", "cache", "extension.zip"), copied);
        Assert.Equal("archive", File.ReadAllText(copied));
    }

    [Fact]
    public void ExtensionExtraction_handlesDirectoryEntriesAndRequiresExactlyOneManifest()
    {
        var archive = Path.Combine(_root, "extension.zip");
        using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
        {
            zip.CreateEntry("folder/");
            WriteZipEntry(zip, "extension.yml", "schema_version: \"1.0\"");
            WriteZipEntry(zip, "README.md", "# extension");
        }
        var extracted = Invoke<string>("ExtractExtensionSource", _root, archive);
        Assert.Equal(Path.Combine(_root, ".engloop-overlay", "cache", "extension-source"), extracted);
        Assert.True(File.Exists(Path.Combine(extracted, "extension.yml")));

        var invalid = Path.Combine(_root, "invalid.zip");
        using (ZipFile.Open(invalid, ZipArchiveMode.Create)) { }
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("ExtractExtensionSource", _root, invalid));
        Directory.Delete(Path.Combine(_root, ".engloop-overlay", "cache", "extension-source"), recursive: true);
        Assert.Throws<InvalidDataException>(() => Invoke<string>("ExtractExtensionSource", _root, invalid));

        var escaped = Path.Combine(_root, "escaped.zip");
        using (var zip = ZipFile.Open(escaped, ZipArchiveMode.Create))
        {
            WriteZipEntry(zip, "../escape.txt", "bad");
        }
        Directory.Delete(Path.Combine(_root, ".engloop-overlay", "cache", "extension-source"), recursive: true);
        Assert.Throws<InvalidDataException>(() => Invoke<string>("ExtractExtensionSource", _root, escaped));
    }

    [Fact]
    public void LocalExcludeAndOverlayHook_helpers_areIdempotentAndOwned()
    {
        var exclude = Path.Combine(_root, ".git", "info", "exclude");
        File.WriteAllText(exclude, "existing\n");
        Invoke<object?>("WriteOverlayExcludes", exclude, "clean");
        var once = File.ReadAllText(exclude);
        Invoke<object?>("WriteOverlayExcludes", exclude, "clean");
        Assert.Equal(once, File.ReadAllText(exclude));
        Assert.Contains("# >>> ELK_OVERLAY_MANAGED >>>", once);
        Assert.Contains("/.engloop/", once);

        Invoke<object?>("InstallHook", _root, "pre-commit", "staged", "clean");
        var hook = File.ReadAllText(Path.Combine(_root, ".git", "hooks", "pre-commit"));
        Assert.Contains("ELK_OVERLAY_HOOK", hook);
        Assert.Contains("git diff --cached", hook);
        Assert.DoesNotContain("dotnet", hook);
    }

    [Theory]
    [InlineData("")]
    [InlineData("custom rule")]
    [InlineData("/first\r\n# mixed\nlast")]
    [InlineData("\uFEFF# keep BOM\r\n/last\r\n")]
    [InlineData("one\n\n")]
    public void ManagedExclude_preservesUsersBytesAcrossRegistrationAndRemoval(string original)
    {
        var path = Path.Combine(_root, ".git", "info", "exclude");
        File.WriteAllText(path, original);
        Invoke<object?>("WriteOverlayExcludes", path, "clean");
        Invoke<object?>("WriteManagedExcludeBlock", path, (object)new[] { "/specs/001-new work/" });
        var managed = Invoke<string>("ReadExclude", path);
        Assert.Equal(original, Invoke<string>("WithoutExcludeBlock", managed));
        var separated = original.Length == 0 || original.EndsWith('\n') ? original : original + "\n";
        Assert.Equal(separated + "/late-rule\r\n", Invoke<string>("WithoutExcludeBlock", managed + "/late-rule\r\n"));
    }

    [Theory]
    [InlineData("# <<< ELK_OVERLAY_MANAGED <<<")]
    [InlineData("# >>> ELK_OVERLAY_MANAGED >>> v2\n# >>> ELK_OVERLAY_MANAGED >>>\n# <<< ELK_OVERLAY_MANAGED <<<\n")]
    [InlineData("# >>> ELK_OVERLAY_MANAGED >>>\n# <<< ELK_OVERLAY_MANAGED <<<\n# <<< ELK_OVERLAY_MANAGED <<<\n")]
    [InlineData("# <<< ELK_OVERLAY_MANAGED <<<\n# >>> ELK_OVERLAY_MANAGED >>>\n")]
    [InlineData("# >>> ELK_OVERLAY_MANAGED >>>\n# <<< ELK_OVERLAY_MANAGED <<< trailing text\n")]
    [InlineData("# >>> ELK_OVERLAY_MANAGED >>> v3\n# <<< ELK_OVERLAY_MANAGED <<<\n")]
    public void ManagedExclude_refusesAmbiguousOwnershipWithoutLosingRules(string markers)
    {
        var path = Path.Combine(_root, ".git", "info", "exclude");
        var original = "before\r\n" + markers + "\r\nafter";
        File.WriteAllText(path, original);
        var error = Assert.Throws<InvalidOperationException>(() => Invoke<object?>("WriteOverlayExcludes", path, "clean"));
        Assert.Equal("overlay-exclude-block-malformed", error.Message);
        Assert.Equal(original, File.ReadAllText(path));
    }

    [Fact]
    public void OverlayHelpers_coverMissingExcludeRollbackAndFileComparisonAlternatives()
    {
        var missingExclude = Path.Combine(_root, "missing", "exclude");
        Invoke<object?>("WriteOverlayExcludes", missingExclude, "clean");
        Assert.Contains("ELK_OVERLAY_MANAGED", File.ReadAllText(missingExclude));

        var first = new OverlayFile("a", 1, new string('a', 64));
        var same = new OverlayFile("a", 1, new string('a', 64));
        var changed = new OverlayFile("a", 2, new string('b', 64));
        Assert.True(Invoke<bool>("SameFiles", (IReadOnlyList<OverlayFile>)[first], (IReadOnlyList<OverlayFile>)[same]));
        Assert.False(Invoke<bool>("SameFiles", (IReadOnlyList<OverlayFile>)[first], Array.Empty<OverlayFile>()));
        Assert.False(Invoke<bool>("SameFiles", (IReadOnlyList<OverlayFile>)[first], (IReadOnlyList<OverlayFile>)[changed]));

        Directory.CreateDirectory(Path.Combine(_root, ".engloop"));
        File.WriteAllText(Path.Combine(_root, ".engloop", "file.txt"), "managed");
        var hook = Path.Combine(_root, ".git", "hooks", "pre-commit");
        File.WriteAllText(hook, "ELK_OVERLAY_HOOK");
        Invoke<object?>("RollbackInstall", _root, "original exclude", "clean");
        Assert.False(Directory.Exists(Path.Combine(_root, ".engloop")));
        Assert.False(File.Exists(hook));
    }

    [Fact]
    public void HookBaselineAndSharedMetadataHelpers_coverEveryRestoreState()
    {
        var hooks = Path.Combine(_root, ".git", "hooks");
        var baselineRoot = Path.Combine(_root, ".engloop-overlay", "hooks");
        Directory.CreateDirectory(hooks);
        Directory.CreateDirectory(baselineRoot);

        var restored = "coverage-restored";
        File.WriteAllText(Path.Combine(baselineRoot, restored + ".before"), "baseline");
        Invoke<object?>("RestoreOverlayHooks", _root, (IReadOnlyList<string>)[restored]);
        Assert.Equal("baseline", File.ReadAllText(Path.Combine(hooks, restored)));

        var removed = "coverage-removed";
        File.WriteAllText(Path.Combine(hooks, removed), "wrapper");
        File.WriteAllText(Path.Combine(baselineRoot, removed + ".absent"), "absent");
        Invoke<object?>("RestoreOverlayHooks", _root, (IReadOnlyList<string>)[removed]);
        Assert.False(File.Exists(Path.Combine(hooks, removed)));

        var legacy = "coverage-legacy";
        File.WriteAllText(Path.Combine(hooks, legacy), "wrapper");
        File.WriteAllText(Path.Combine(hooks, legacy + ".elk-prior"), "prior");
        Invoke<object?>("RestoreOverlayHooks", _root, (IReadOnlyList<string>)[legacy]);
        Assert.Equal("prior", File.ReadAllText(Path.Combine(hooks, legacy)));

        var preserved = "coverage-preserved";
        File.WriteAllText(Path.Combine(hooks, preserved), "old-wrapper");
        Invoke<object?>("RestoreOverlayHooks", _root, (IReadOnlyList<string>)[preserved]);
        Assert.Equal("old-wrapper", File.ReadAllText(Path.Combine(hooks, preserved)));

        File.WriteAllText(Path.Combine(hooks, "pre-commit"), "first");
        var presentSnapshots = Invoke<object>("CaptureHookSnapshots", _root);
        Invoke<object?>("WriteHookBaselines", _root, presentSnapshots);
        File.WriteAllText(Path.Combine(hooks, "pre-commit"), "second");
        presentSnapshots = Invoke<object>("CaptureHookSnapshots", _root);
        Invoke<object?>("WriteHookBaselines", _root, presentSnapshots);
        Assert.Equal("second", File.ReadAllText(Path.Combine(baselineRoot, "pre-commit.before")));

        var specify = Path.Combine(_root, ".specify");
        var registry = Path.Combine(specify, "extensions", ".registry");
        Directory.CreateDirectory(Path.GetDirectoryName(registry)!);
        File.WriteAllText(registry, "before");
        var snapshot = Invoke<object>("CaptureDirectorySnapshot", _root, ".specify");
        File.WriteAllText(registry, "changed");
        var extensionsYml = Path.Combine(specify, "extensions.yml");
        File.WriteAllText(extensionsYml, "created-after-snapshot");
        Invoke<object?>("RestoreSharedHostMetadata", _root, snapshot);
        Assert.Equal("before", File.ReadAllText(registry));
        Assert.False(File.Exists(extensionsYml));
        Invoke<object?>("AssertSharedHostMetadataPreserved", _root, snapshot);
    }

    [Fact]
    public void RegistrationAndPreflightHelpers_coverForbiddenTrackedHistoryAndFileConflictBranches()
    {
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("NormalizeRegisteredPath", _root, ".git"));
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("NormalizeRegisteredPath", _root, ".git/config"));
        Assert.Equal("safe/path", Invoke<string>("NormalizeRegisteredPath", _root, "safe/path"));

        var head = RunGitOutput("rev-parse", "HEAD").Trim();
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("RejectRegisteredLeakage", _root, head, (IEnumerable<string>)["README.md"]));

        File.WriteAllText(Path.Combine(_root, "history-only.txt"), "history");
        RunGit("add", "history-only.txt");
        RunGit("commit", "-m", "history path");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("RejectRegisteredLeakage", _root, head, (IEnumerable<string>)["history-only.txt"]));

        var foreignHook = Path.Combine(_root, ".git", "hooks", "coverage-clean-conflict");
        File.WriteAllText(foreignHook, "foreign");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("InstallHook", _root, "coverage-clean-conflict", "staged", "clean"));

        File.WriteAllText(Path.Combine(_root, ".engloop"), "file conflict");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("PreflightInstall", _root, "clean"));
    }

    [Fact]
    public void InitializationAndStableSurface_helpers_writeExplicitUnprovenOverlayState_andFailClosedWhenAbsent()
    {
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("WaitForGeneratedSurface", _root));

        Invoke<object?>("WriteInitialOverlayFiles", _root, "private-product");
        var config = File.ReadAllText(Path.Combine(_root, ".engloop", "config.json"));
        Assert.Contains("\"overlayMode\": true", config);
        Assert.Contains("\"productId\": \"private-product\"", config);
        Assert.Contains("\"status\": \"unproven\"", config);
        Assert.Contains("overlay-local draft", File.ReadAllText(Path.Combine(_root, "NORTHSTAR.md")));
    }

    [Fact]
    public void ManagedPathAndIdentity_helpers_areConservative()
    {
        var manifest = new OverlayManifest(
            OverlayManifest.CurrentSchemaVersion, "product", "repository", null, "base", DateTimeOffset.UtcNow,
            [".engloop", "NORTHSTAR.md"], [], [], "1.8.0", "package.nupkg", "extension", []);
        Assert.True(OverlayArchive.IsManagedPath(manifest, ".engloop/config.json"));
        Assert.True(OverlayArchive.IsManagedPath(manifest, "NORTHSTAR.md"));
        Assert.False(OverlayArchive.IsManagedPath(manifest, "LEARNINGS.md"));
        var subdirectory = Path.Combine(_root, "sub");
        Directory.CreateDirectory(subdirectory);
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("RequireGitRoot", subdirectory));
    }

    [Fact]
    public void GeneratedSurfaceAndManifest_helpers_stabilizeAndRoundTrip()
    {
        var agents = Path.Combine(_root, ".github", "agents");
        var prompts = Path.Combine(_root, ".github", "prompts");
        Directory.CreateDirectory(agents);
        Directory.CreateDirectory(prompts);
        var ids = new[]
        {
            "01-northstar", "02-scaffold", "03-architect", "04-refactor", "05-model",
            "06-explore", "07-validate", "08-unittest", "09-debugger-walk-thru", "10-codereview-prepare",
            "11-codereview-campaign", "12-codereview-address", "13-codereview-reply-resolve",
            "20-incident", "21-postmortem", "22-repair", "23-happy-minute", "30-token-efficiency-analyze",
            "31-token-efficiency-implement", "40-refactor-plan", "41-deadcode", "42-learnings-pyramid",
            "50-handoff-create", "60-overlay-pack", "61-overlay-remove",
            "70-six-pager-create", "71-powerpnt-create", "72-academic-paper-create", "80-upgrade-elk",
        };
        foreach (var id in ids)
        {
            File.WriteAllText(Path.Combine(agents, $"speckit.engloop.{id}.agent.md"), "agent");
            File.WriteAllText(Path.Combine(prompts, $"speckit.engloop.{id}.prompt.md"), "prompt");
        }
        Invoke<object?>("WaitForGeneratedSurface", _root);

        Directory.CreateDirectory(Path.Combine(_root, ".engloop"));
        File.WriteAllText(Path.Combine(_root, ".engloop", "config.json"), "{}");
        var manifest = Invoke<OverlayManifest>("CreateCurrentManifest", _root, "clean", "private-product", "private-repository", "1.8.1", ".engloop-overlay/packages/tool.nupkg", "extension");
        Assert.Contains(manifest.Files, file => file.RelativePath == ".engloop/config.json");
        Invoke<object?>("WriteManifest", _root, manifest);
        var read = Invoke<OverlayManifest>("ReadManifest", _root);
        Assert.Equal(manifest.RepositoryId, read.RepositoryId);
        Assert.Equal(manifest.Files.Select(file => file.RelativePath), read.Files.Select(file => file.RelativePath));

        var gitInfo = Invoke<string>("GetGitPath", _root, "info/exclude");
        Assert.True(Path.IsPathRooted(gitInfo));
        Assert.Equal("fallback", Invoke<string>("GetOption", new[] { "--other", "x" }, "--wanted", "fallback"));
        Assert.Throws<FileNotFoundException>(() => Invoke<string>("RequireExistingFile", new[] { "--file", Path.Combine(_root, "missing") }, "--file"));
    }

    [Fact]
    public void DerivedRepositoryIdentity_usesOrigin_thenRootHistory_andFailsWithoutEither()
    {
        RunGit("remote", "add", "origin", "https://example.invalid/identity.git");
        var fromOrigin = Invoke<string>("DeriveRepositoryIdentity", _root);
        Assert.StartsWith("origin-", fromOrigin, StringComparison.Ordinal);

        RunGit("remote", "remove", "origin");
        var fromHistory = Invoke<string>("DeriveRepositoryIdentity", _root);
        Assert.StartsWith("history-", fromHistory, StringComparison.Ordinal);

        var empty = Path.Combine(_root, "identity-empty");
        Directory.CreateDirectory(empty);
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = empty,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add("init");
        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("DeriveRepositoryIdentity", empty));
    }



    [Fact]
    public void SecretAndOptionHelpers_failClosed()
    {
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("RejectSecretLikePaths", (object)new[] { new OverlayFile(".env.local", 1, new string('a', 64)) }));
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("RejectSecretLikePaths", (object)new[] { new OverlayFile("credentials.json", 1, new string('a', 64)) }));
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("RejectSecretLikePaths", (object)new[] { new OverlayFile("auth/api-token.json", 1, new string('a', 64)) }));
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("RejectSecretLikePaths", (object)new[] { new OverlayFile("secrets/deploy.key", 1, new string('a', 64)) }));
        Invoke<object?>("RejectSecretLikePaths", (object)new[] { new OverlayFile(".github/agents/speckit.engloop.30-token-efficiency-analyze.agent.md", 1, new string('a', 64)) });
        Invoke<object?>("RejectSecretLikePaths", (object)new[] { new OverlayFile(".engloop/config.json", 1, new string('a', 64)) });

        Assert.Throws<InvalidOperationException>(() => Invoke<string>("RequireOption", (object)Array.Empty<string>(), "--required"));
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("NormalizeHostMode", "invalid"));
        Assert.Equal("coexist", Invoke<string>("NormalizeHostMode", "coexist"));
        Assert.Throws<InvalidOperationException>(() => Invoke<IReadOnlyList<string>>("GetOptions", new[] { "--file" }, "--file"));
        Assert.Equal(["one", "two"], Invoke<IReadOnlyList<string>>("GetOptions", new[] { "--file", "one", "--file", "two" }, "--file"));
    }

    [Fact]
    public void ExcludeAndSnapshotHelpers_failClosedAndRestoreExactState()
    {
        var exclude = Path.Combine(_root, ".git", "info", "exclude");
        File.WriteAllText(exclude, "# >>> ELK_OVERLAY_MANAGED >>>\nmissing end\n");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("WriteManagedExcludeBlock", exclude, (object)new[] { "/runtime/" }));

        var shared = Path.Combine(_root, ".github", "agents");
        Directory.CreateDirectory(shared);
        Directory.CreateDirectory(Path.Combine(shared, "preexisting"));
        File.WriteAllText(Path.Combine(shared, "existing.md"), "before");
        var snapshot = Invoke<object>("CaptureDirectorySnapshot", _root, ".github/agents");
        File.WriteAllText(Path.Combine(shared, "existing.md"), "changed");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSnapshotPreserved", _root, snapshot));
        File.Delete(Path.Combine(shared, "existing.md"));
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSnapshotPreserved", _root, snapshot));
        File.WriteAllText(Path.Combine(shared, "existing.md"), "changed");
        File.WriteAllText(Path.Combine(shared, "new.md"), "new");
        Directory.CreateDirectory(Path.Combine(shared, "incomplete", "subdir"));
        Invoke<object?>("RemoveNewDirectoryFiles", _root, snapshot);
        Assert.False(File.Exists(Path.Combine(shared, "new.md")));
        Assert.False(Directory.Exists(Path.Combine(shared, "incomplete")));
        Assert.True(Directory.Exists(Path.Combine(shared, "preexisting")));
        Invoke<object?>("RestoreDirectorySnapshot", _root, snapshot);
        Assert.Equal("before", File.ReadAllText(Path.Combine(shared, "existing.md")));
    }

    [Fact]
    public void CoexistPreflightAndHookChain_failClosed_andHookSnapshotsRestore()
    {
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("PreflightInstall", _root, "coexist"));

        Directory.CreateDirectory(Path.Combine(_root, ".specify", "extensions"));
        File.WriteAllText(Path.Combine(_root, ".specify", "extensions", ".registry"), "tracked");
        RunGit("add", "-f", ".specify/extensions/.registry");
        var metadata = Path.Combine(_root, ".specify", "integration.json");
        Assert.Equal("overlay-copilot-integration-missing", Assert.Throws<InvalidOperationException>(() =>
            Invoke<object?>("PreflightInstall", _root, "coexist")).Message);
        foreach (var invalid in new[]
        {
            "{}",
            """{"default_integration":"other"}""",
            """{"default_integration":"copilot"}""",
            """{"default_integration":"copilot","integration_settings":{}}""",
            """{"default_integration":"copilot","integration_settings":{"copilot":{}}}"""
        })
        {
            File.WriteAllText(metadata, invalid);
            var failure = Assert.Throws<InvalidOperationException>(() => Invoke<object?>("PreflightInstall", _root, "coexist"));
            Assert.Contains("overlay-requires-copilot-commands-layout", failure.Message);
        }
        File.WriteAllText(metadata, """{"default_integration":"copilot","integration_settings":{"copilot":{"invoke_separator":"-"}}}""");
        var error = Assert.Throws<InvalidOperationException>(() => Invoke<object?>("PreflightInstall", _root, "coexist"));
        Assert.Contains("overlay-requires-copilot-commands-layout", error.Message);
        Assert.False(File.Exists(Path.Combine(_root, ".config", "dotnet-tools.json")));
        File.WriteAllText(metadata, """{"default_integration":"copilot","integration_settings":{"copilot":{"invoke_separator":"."}}}""");
        Invoke<object?>("PreflightInstall", _root, "coexist");
        RunGit("reset", "--", ".specify/extensions/.registry");

        var prePush = Path.Combine(_root, ".git", "hooks", "pre-push");
        File.WriteAllText(prePush, "prior hook");
        var snapshots = Invoke<object>("CaptureHookSnapshots", _root);
        File.WriteAllText(prePush + ".elk-prior", "chain collision");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("InstallHook", _root, "pre-push", "push", "coexist"));

        File.WriteAllText(prePush, "changed");
        Invoke<object?>("RestoreHookSnapshots", _root, snapshots);
        Assert.Equal("prior hook", File.ReadAllText(prePush));
        Assert.False(File.Exists(prePush + ".elk-prior"));
    }

    [Fact]
    public void SharedHostMetadataHelpers_restoreAndDetectPresentAbsentChangedAndTrackedStates()
    {
        var specify = Path.Combine(_root, ".specify");
        var registry = Path.Combine(specify, "extensions", ".registry");
        var extensionsYml = Path.Combine(specify, "extensions.yml");
        Directory.CreateDirectory(Path.GetDirectoryName(registry)!);
        File.WriteAllText(registry, "registry-before");
        File.WriteAllText(extensionsYml, "extensions-before");
        var snapshot = Invoke<object>("CaptureDirectorySnapshot", _root, ".specify");

        Assert.False(Invoke<bool>("HasTrackedSharedHostMetadata", _root));
        RunGit("add", "-f", ".specify/extensions/.registry");
        Assert.True(Invoke<bool>("HasTrackedSharedHostMetadata", _root));
        RunGit("reset", "--", ".specify/extensions/.registry");

        File.WriteAllText(registry, "registry-changed");
        File.Delete(extensionsYml);
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSharedHostMetadataPreserved", _root, snapshot));
        Invoke<object?>("RestoreSharedHostMetadata", _root, snapshot);
        Invoke<object?>("AssertSharedHostMetadataPreserved", _root, snapshot);
        Assert.Equal("registry-before", File.ReadAllText(registry));
        Assert.Equal("extensions-before", File.ReadAllText(extensionsYml));

        File.Delete(registry);
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSharedHostMetadataPreserved", _root, snapshot));
        Invoke<object?>("RestoreSharedHostMetadata", _root, snapshot);

        Directory.Delete(specify, recursive: true);
        Directory.CreateDirectory(specify);
        var emptySnapshot = Invoke<object>("CaptureDirectorySnapshot", _root, ".specify");
        Directory.CreateDirectory(Path.GetDirectoryName(registry)!);
        File.WriteAllText(registry, "unexpected");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSharedHostMetadataPreserved", _root, emptySnapshot));
        Invoke<object?>("RestoreSharedHostMetadata", _root, emptySnapshot);
        Assert.False(File.Exists(registry));
        Invoke<object?>("AssertSharedHostMetadataPreserved", _root, emptySnapshot);
    }

    [Fact]
    public void ProtectedState_rejectsMissingToolManifestAndPackage()
    {
        Directory.CreateDirectory(Path.Combine(_root, "managed"));
        var manifest = new OverlayManifest(
            OverlayManifest.CurrentSchemaVersion, "product", "repository", null,
            RunGitOutput("rev-parse", "HEAD").Trim(), DateTimeOffset.UtcNow,
            ["managed"], ["/managed/"], [], "1.8.2", "managed/tool.nupkg", "extension", []);
        Assert.Throws<InvalidOperationException>(() => Invoke<object>("EnsureProtected", _root, manifest, "all"));

        Directory.CreateDirectory(Path.Combine(_root, ".config"));
        File.WriteAllText(Path.Combine(_root, ".config", "dotnet-tools.json"), "{}");
        var withManifest = manifest with
        {
            ManagedRoots = ["managed", ".config"],
            ExcludePatterns = ["/managed/", "/.config/"],
        };
        File.WriteAllText(Path.Combine(_root, ".git", "info", "exclude"), "/managed/\n/.config/\n");
        Assert.Throws<InvalidOperationException>(() => Invoke<object>("EnsureProtected", _root, withManifest, "all"));
    }

    [Fact]
    public void Rollback_removesOnlyOwnedPathsAndRestoresExcludeAndHooks()
    {
        var exclude = Path.Combine(_root, ".git", "info", "exclude");
        var original = "original-exclude\n";
        File.WriteAllText(exclude, original);
        Directory.CreateDirectory(Path.Combine(_root, ".engloop"));
        Directory.CreateDirectory(Path.Combine(_root, ".engloop-overlay"));
        Directory.CreateDirectory(Path.Combine(_root, ".specify"));
        Directory.CreateDirectory(Path.Combine(_root, ".github", "agents"));
        Directory.CreateDirectory(Path.Combine(_root, ".github", "prompts"));
        Directory.CreateDirectory(Path.Combine(_root, ".vscode"));
        Directory.CreateDirectory(Path.Combine(_root, ".config"));
        File.WriteAllText(Path.Combine(_root, "NORTHSTAR.md"), "local");
        File.WriteAllText(Path.Combine(_root, "LEARNINGS.md"), "local");
        File.WriteAllText(Path.Combine(_root, ".git", "hooks", "pre-commit"), "# ELK_OVERLAY_HOOK\n");
        File.WriteAllText(Path.Combine(_root, ".git", "hooks", "pre-push"), "# ELK_OVERLAY_HOOK\n");

        Invoke<object?>("RollbackInstall", _root, original, "clean");
        Assert.Equal(original, File.ReadAllText(exclude));
        Assert.False(Directory.Exists(Path.Combine(_root, ".engloop")));
        Assert.False(Directory.Exists(Path.Combine(_root, ".engloop-overlay")));
        Assert.False(File.Exists(Path.Combine(_root, "NORTHSTAR.md")));
        Assert.False(File.Exists(Path.Combine(_root, ".git", "hooks", "pre-commit")));
    }

    [Fact]
    public void RemovalHelpers_validatePlanExcludeHooksAndSharedHostState()
    {
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("WithoutExcludeBlock", "unrelated\n"));
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("WithoutExcludeBlock", "# >>> ELK_OVERLAY_MANAGED >>>\nmissing-end\n"));
        Assert.Equal("before\nafter\n", Invoke<string>("WithoutExcludeBlock", "before\n# >>> ELK_OVERLAY_MANAGED >>>\n/owned/\n# <<< ELK_OVERLAY_MANAGED <<<\nafter\n"));

        var hooks = Path.Combine(_root, ".git", "hooks");
        File.WriteAllText(Path.Combine(hooks, "pre-commit"), "foreign");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("PreflightRemovalHooks", _root, (object)new[] { "pre-commit" }));
        File.WriteAllText(Path.Combine(hooks, "pre-commit"), "# ELK_OVERLAY_HOOK\n");
        Invoke<object?>("PreflightRemovalHooks", _root, (object)new[] { "pre-commit" });

        Directory.CreateDirectory(Path.Combine(_root, "owned", "child"));
        File.WriteAllText(Path.Combine(_root, "owned", "child", "x.txt"), "x");
        var manifest = new OverlayManifest(
            OverlayManifest.CurrentSchemaVersion, "product", "repository", null,
            RunGitOutput("rev-parse", "HEAD").Trim(), DateTimeOffset.UtcNow,
            ["owned", "owned/child", "owned/file.txt"], ["/owned/"], [], "1.9.0",
            "owned/tool.nupkg", "extension", []);
        var plan = (System.Collections.IEnumerable)Invoke<object>("BuildRemovalPlan", _root, manifest);
        Assert.Single(plan.Cast<object>());

        Directory.CreateDirectory(Path.Combine(_root, ".github", "agents"));
        File.WriteAllText(Path.Combine(_root, ".github", "agents", "existing.md"), "original");
        var quarantine = Path.Combine(_root, ".git", "remove-test");
        Directory.CreateDirectory(quarantine);
        Invoke<object?>("CaptureSharedHostFilesForRollback", _root, quarantine);
        Invoke<object?>("AssertSharedHostFilesPreserved", _root, quarantine, manifest);
        File.WriteAllText(Path.Combine(_root, ".github", "agents", "existing.md"), "changed");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSharedHostFilesPreserved", _root, quarantine, manifest));
        Invoke<object?>("RestoreSharedHostFilesFromQuarantine", _root, quarantine);
        Assert.Equal("original", File.ReadAllText(Path.Combine(_root, ".github", "agents", "existing.md")));
    }

    [Fact]
    public void RemovalRollbackHelpers_restoreFilesDirectories_andEmptyExclude()
    {
        Assert.Equal(string.Empty, Invoke<string>("WithoutExcludeBlock",
            "# >>> ELK_OVERLAY_MANAGED >>>\n/owned/\n# <<< ELK_OVERLAY_MANAGED <<<\n"));

        Assert.Throws<InvalidOperationException>(() =>
            Invoke<object?>("PreflightRemovalHooks", _root, (object)new[] { "missing-hook" }));

        var fileSource = Path.Combine(_root, "restored", "file.txt");
        var fileQuarantine = Path.Combine(_root, ".git", "quarantine", "file.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(fileQuarantine)!);
        File.WriteAllText(fileQuarantine, "file-content");

        var directorySource = Path.Combine(_root, "restored-directory");
        var directoryQuarantine = Path.Combine(_root, ".git", "quarantine", "directory");
        Directory.CreateDirectory(directoryQuarantine);
        File.WriteAllText(Path.Combine(directoryQuarantine, "child.txt"), "directory-content");

        var moved = new List<(string Source, string Quarantine, bool Directory)>
        {
            (fileSource, fileQuarantine, false),
            (directorySource, directoryQuarantine, true),
            (Path.Combine(_root, "missing-file"), Path.Combine(_root, ".git", "missing-file"), false),
            (Path.Combine(_root, "missing-directory"), Path.Combine(_root, ".git", "missing-directory"), true),
        };
        Invoke<object?>("RestoreMovedPaths", moved);
        Assert.Equal("file-content", File.ReadAllText(fileSource));
        Assert.Equal("directory-content", File.ReadAllText(Path.Combine(directorySource, "child.txt")));

        var quarantine = Path.Combine(_root, ".git", "shared-missing");
        Directory.CreateDirectory(Path.Combine(quarantine, "shared", ".github", "agents"));
        File.WriteAllText(Path.Combine(quarantine, "shared", ".github", "agents", "existing.md"), "expected");
        var manifest = new OverlayManifest(
            OverlayManifest.CurrentSchemaVersion, "product", "repository", null,
            RunGitOutput("rev-parse", "HEAD").Trim(), DateTimeOffset.UtcNow,
            [".engloop"], ["/.engloop/"], [], "1.9.0", ".engloop/tool.nupkg", "extension", []);
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("AssertSharedHostFilesPreserved", _root, quarantine, manifest));
    }

    [Fact]
    public void RemovalBranchMatrix_coversMissingExclude_priorHook_andMovedPathAbsence()
    {
        var exclude = Path.Combine(_root, ".git", "info", "exclude");
        File.Delete(exclude);
        Assert.Throws<InvalidOperationException>(() => Invoke<string>("WithoutExcludeBlock", string.Empty));

        var hooks = Path.Combine(_root, ".git", "hooks");
        var prePush = Path.Combine(hooks, "pre-push");
        File.WriteAllText(prePush, "# ELK_OVERLAY_HOOK\n");
        File.WriteAllText(prePush + ".elk-prior", "prior");
        var snapshots = Invoke<object>("CaptureHookSnapshots", _root);
        File.Delete(prePush);
        File.Delete(prePush + ".elk-prior");
        Invoke<object?>("RestoreHookSnapshots", _root, snapshots);
        Assert.Equal("prior", File.ReadAllText(prePush + ".elk-prior"));

        var foreign = Path.Combine(hooks, "pre-commit");
        File.WriteAllText(foreign, "foreign");
        Assert.Throws<InvalidOperationException>(() => Invoke<object?>("PreflightRemovalHooks", _root, (object)new[] { "pre-commit" }));

        var sourceFile = Path.Combine(_root, "owned.txt");
        var quarantineFile = Path.Combine(_root, ".git", "q", "owned.txt");
        File.WriteAllText(sourceFile, "owned");
        var moved = new List<(string Source, string Quarantine, bool Directory)>();
        Invoke<object?>("MoveToQuarantine", sourceFile, quarantineFile, false, moved);
        Assert.False(File.Exists(sourceFile));
        Assert.True(File.Exists(quarantineFile));
        Invoke<object?>("RestoreMovedPaths", moved);
        Assert.Equal("owned", File.ReadAllText(sourceFile));

        var sourceDirectory = Path.Combine(_root, "owned-dir");
        var quarantineDirectory = Path.Combine(_root, ".git", "q", "owned-dir");
        Directory.CreateDirectory(sourceDirectory);
        File.WriteAllText(Path.Combine(sourceDirectory, "child"), "child");
        moved.Clear();
        Invoke<object?>("MoveToQuarantine", sourceDirectory, quarantineDirectory, true, moved);
        Assert.False(Directory.Exists(sourceDirectory));
        Invoke<object?>("RestoreMovedPaths", moved);
        Assert.Equal("child", File.ReadAllText(Path.Combine(sourceDirectory, "child")));
    }

    [Fact]
    public void HookBaselineAndQuarantineFailureMatrix_coversAllRemovalStates()
    {
        var hooks = Path.Combine(_root, ".git", "hooks");
        var overlayHooks = Path.Combine(_root, ".engloop-overlay", "hooks");
        Directory.CreateDirectory(overlayHooks);

        var restore = Path.Combine(hooks, "restore");
        File.WriteAllText(restore, "current-wrapper");
        File.WriteAllText(restore + ".elk-prior", "intermediate-prior");
        File.WriteAllText(Path.Combine(overlayHooks, "restore.before"), "original-before");

        var absent = Path.Combine(hooks, "absent");
        File.WriteAllText(absent, "current-wrapper");
        File.WriteAllText(absent + ".elk-prior", "intermediate-prior");
        File.WriteAllText(Path.Combine(overlayHooks, "absent.absent"), "absent");

        var legacyPrior = Path.Combine(hooks, "legacy-prior");
        File.WriteAllText(legacyPrior, "current-wrapper");
        File.WriteAllText(legacyPrior + ".elk-prior", "legacy-original");

        var legacyWrapper = Path.Combine(hooks, "legacy-wrapper");
        File.WriteAllText(legacyWrapper, "legacy-wrapper-content");

        Invoke<object?>("RestoreOverlayHooks", _root, (object)new[] { "restore", "absent", "legacy-prior", "legacy-wrapper" });
        Assert.Equal("original-before", File.ReadAllText(restore));
        Assert.False(File.Exists(restore + ".elk-prior"));
        Assert.False(File.Exists(absent));
        Assert.False(File.Exists(absent + ".elk-prior"));
        Assert.Equal("legacy-original", File.ReadAllText(legacyPrior));
        Assert.Equal("legacy-wrapper-content", File.ReadAllText(legacyWrapper));

        File.WriteAllText(Path.Combine(hooks, "captured"), "captured-content");
        var snapshots = Invoke<object>("CaptureHookSnapshots", _root);
        Directory.Delete(Path.Combine(_root, ".engloop-overlay"), recursive: true);
        Invoke<object?>("WriteHookBaselines", _root, snapshots);
        Assert.True(File.Exists(Path.Combine(_root, ".engloop-overlay", "hooks", "pre-commit.absent")));
        Assert.True(File.Exists(Path.Combine(_root, ".engloop-overlay", "hooks", "pre-push.absent")));

        var moved = new List<(string Source, string Quarantine, bool Directory)>();
        var sourceFile = Path.Combine(_root, "failure-file");
        var destinationFile = Path.Combine(_root, ".git", "failure-file");
        File.WriteAllText(sourceFile, "source");
        File.WriteAllText(destinationFile, "collision");
        var fileError = Assert.Throws<IOException>(() => Invoke<object?>("MoveToQuarantine", sourceFile, destinationFile, false, moved));
        Assert.Contains("operation=file", fileError.Message);

        var sourceDirectory = Path.Combine(_root, "failure-directory");
        var destinationDirectory = Path.Combine(_root, ".git", "failure-directory");
        Directory.CreateDirectory(sourceDirectory);
        Directory.CreateDirectory(destinationDirectory);
        File.WriteAllText(Path.Combine(sourceDirectory, "child"), "source");
        File.WriteAllText(Path.Combine(destinationDirectory, "child"), "collision");
        var directoryError = Assert.Throws<IOException>(() => Invoke<object?>("MoveToQuarantine", sourceDirectory, destinationDirectory, true, moved));
        Assert.Contains("operation=directory-children-first", directoryError.Message);
    }

    [Fact]
    public async Task MoveToQuarantine_retriesSharingViolation_andRecordsRollbackImmediately()
    {
        var sourceDirectory = Path.Combine(_root, "sharing-source");
        var destinationDirectory = Path.Combine(_root, ".git", "sharing-destination");
        Directory.CreateDirectory(sourceDirectory);
        var unlockedPath = Path.Combine(sourceDirectory, "a-unlocked.txt");
        var lockedPath = Path.Combine(sourceDirectory, "Update-EngLoopKit.ps1");
        File.WriteAllText(unlockedPath, "unlocked");
        File.WriteAllText(lockedPath, "locked");

        var stream = new FileStream(lockedPath, FileMode.Open, FileAccess.Read, FileShare.None);
        var release = Task.Run(async () =>
        {
            await Task.Delay(1800);
            stream.Dispose();
        });
        var moved = new List<(string Source, string Quarantine, bool Directory)>();

        Invoke<object?>("MoveToQuarantine", sourceDirectory, destinationDirectory, true, moved);
        await release;

        Assert.False(Directory.Exists(sourceDirectory));
        Assert.True(File.Exists(Path.Combine(destinationDirectory, "a-unlocked.txt")));
        Assert.True(File.Exists(Path.Combine(destinationDirectory, "Update-EngLoopKit.ps1")));
        Assert.Contains(moved, item => item.Source == unlockedPath && !item.Directory);
        Assert.Contains(moved, item => item.Source == lockedPath && !item.Directory);
        Assert.Contains(moved, item => item.Source == sourceDirectory && item.Directory);

        Invoke<object?>("RestoreMovedPaths", moved);
        Assert.Equal("unlocked", File.ReadAllText(unlockedPath));
        Assert.Equal("locked", File.ReadAllText(lockedPath));
    }

    private static T Invoke<T>(string name, params object[] args)
    {
        var method = typeof(OverlayCommands).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("private method not found: " + name);
        try
        {
            return (T)method.Invoke(null, args)!;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    private void RunGit(params string[] args)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = _root, RedirectStandardError = true, UseShellExecute = false };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.WaitForExit();
        if (process.ExitCode != 0) throw new Xunit.Sdk.XunitException(process.StandardError.ReadToEnd());
    }

    private string RunGitOutput(params string[] args)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = _root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new Xunit.Sdk.XunitException(process.StandardError.ReadToEnd());
        return output;
    }

    private static void WriteZipEntry(ZipArchive archive, string name, string text)
    {
        var entry = archive.CreateEntry(name);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(text);
    }



    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); } catch { }
    }
}
