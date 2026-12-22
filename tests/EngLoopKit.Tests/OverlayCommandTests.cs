using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using EngLoopKit.Components.Overlay;
using EngLoopKit.Tool;
using Xunit;

namespace EngLoopKit.Tests;

/// <summary>
/// End-to-end, non-UI overlay transaction coverage. It uses disposable Git repositories
/// and a uniquely versioned local tool nupkg, so no test writes into a consumer or the
/// checked-in repository state.
/// </summary>
public sealed class OverlayCommandTests : IDisposable
{
    private static readonly string SourceRoot = FindRepoRoot();
    private static readonly string SekAssets = Path.Combine(SourceRoot, ".engloop", "out", "sek-v0.1.4-assets");
    private readonly string _work = Path.Combine(Path.GetTempPath(), "elk-overlay-command-" + Guid.NewGuid().ToString("N"));
    private readonly string _bare;
    private readonly string _source;
    private readonly string _target;
    private readonly string _wrong;
    private readonly string _driver;
    private readonly string _artifactDir;
    private readonly string _archive;
    private readonly string _version = "0.0." + System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000000, int.MaxValue);
    private readonly string _nextVersion = "0.1." + System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000000, int.MaxValue);
    private bool _ownsToolCache;

    public OverlayCommandTests()
    {
        _bare = Path.Combine(_work, "origin.git");
        _source = Path.Combine(_work, "source");
        _target = Path.Combine(_work, "target");
        _wrong = Path.Combine(_work, "wrong");
        _driver = Path.Combine(_work, "driver");
        _artifactDir = Path.Combine(_work, "artifacts");
        _archive = Path.Combine(_work, "private-overlay.zip");
        Directory.CreateDirectory(_work);
        Assert.Equal("specify 1.5.1", Run("specify", _work, "--version").StandardOutput.Trim());
    }

    [Fact]
    public void ExplicitOverlayInstall_verify_pack_unpack_andLocalGitProtection_workEndToEnd()
    {
        CreateRepository();
        var (nupkg, extension) = BuildArtifacts();
        InstallDriver(nupkg);

        // Mode is mandatory; a normal install cannot silently turn into an overlay.
        Assert.NotEqual(0, OverlayCommands.Execute(["install", "--root", _source]));

        File.WriteAllText(Path.Combine(_source, "HANDOFF.md"), "Private design input");
        var exclude = Path.Combine(_source, ".git", "info", "exclude");
        File.WriteAllText(exclude, "# owner rules\r\n/owner", new System.Text.UTF8Encoding(true));
        var initial = File.ReadAllBytes(exclude);
        var installExit = OverlayCommands.Execute([.. InstallArgs(_source, nupkg, extension), "--with-processes"]);
        Assert.True(installExit == 0, OverlayCommands.LastError);
        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _source]));
        var registry = File.ReadAllText(Path.Combine(_source, ".engloop", "numbering-registry.md"));
        Assert.Contains("| IN | 001 |", registry);
        Assert.Contains("| PM | 001 |", registry);
        Assert.Contains("sek 0.1.4", Run("dotnet", _source, "tool", "run", "sek", "--", "version").StandardOutput);
        Assert.True(File.Exists(Path.Combine(_source, ".specify", "extensions", "sek", "skills", "sek-cord-authoring", "SKILL.md")));
        Assert.True(File.Exists(Path.Combine(_source, ".github", "agents", "speckit.bug.test.agent.md")));
        Assert.True(File.Exists(Path.Combine(_source, ".github", "agents", "speckit.assess.decide.agent.md")));

        var managed = new[]
        {
            ".engloop/config.json",
            ".engloop-overlay/manifest.json",
            ".config/dotnet-tools.json",
            ".github/agents/speckit.engloop.01-northstar.agent.md",
        };
        foreach (var path in managed)
        {
            Assert.Equal(0, Run("git", _source, "check-ignore", "-q", "--", path).ExitCode);
            Assert.Equal(string.Empty, Run("git", _source, "ls-files", "--", path).StandardOutput.Trim());
        }
        Assert.Equal("?? HANDOFF.md", Run("git", _source, "status", "--short").StandardOutput.Trim());

        // Normal local pre-commit hook catches force-staging a managed ELK file.
        Assert.Equal(0, Run("git", _source, "add", "-f", ".engloop/config.json").ExitCode);
        var commit = Run("git", _source, ["commit", "-m", "must be blocked"], throwOnFailure: false);
        Assert.NotEqual(0, commit.ExitCode);
        Assert.Contains("overlay-managed-path-staged", commit.StandardOutput + commit.StandardError);
        Assert.Equal(0, Run("git", _source, "reset", "--", ".engloop/config.json").ExitCode);

        // Register after installing the hooks. A normal commit and push must not invoke the .NET tool.
        Assert.Equal(0, OverlayCommands.Execute(["register", "--root", _source, "--directory", "specs/001-private work"]));
        var privatePath = "specs/001-private work/spec.md";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_source, privatePath))!);
        File.WriteAllText(Path.Combine(_source, privatePath), "Private input");
        var localTool = Path.Combine(_source, ".config", "dotnet-tools.json");
        File.Move(localTool, localTool + ".unavailable");
        File.AppendAllText(Path.Combine(_source, "README.md"), "\nOrdinary project change\n");
        Run("git", _source, "commit", "-am", "ordinary change");
        Run("git", _source, "push");
        var protectedRules = File.ReadAllBytes(exclude);
        File.AppendAllText(exclude, "# >>> ELK_OVERLAY_MANAGED >>> v2\n");
        var malformed = Run("git", _source, ["commit", "--allow-empty", "-m", "must not accept an ambiguous guard"], throwOnFailure: false);
        Assert.Contains("overlay-exclude-block-malformed", malformed.StandardError);
        File.WriteAllBytes(exclude, protectedRules);
        Run("git", _source, "switch", "-c", "private-fixture");
        Run("git", _source, "add", "-f", privatePath);
        var privateCommit = Run("git", _source, ["commit", "-m", "private"], throwOnFailure: false);
        Assert.Contains("overlay-managed-path-staged", privateCommit.StandardError);
        Run("git", _source, "commit", "--no-verify", "-m", "deliberate private test fixture");
        Run("git", _source, "switch", "main");
        var push = Run("git", _source, ["push", "origin", "private-fixture"], throwOnFailure: false);
        Assert.NotEqual(0, push.ExitCode);
        Assert.Contains("overlay-managed-path-in-history", push.StandardError);
        File.Move(localTool + ".unavailable", localTool);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_source, privatePath))!);
        File.WriteAllText(Path.Combine(_source, privatePath), "Private input");

        // Plain archives reject secret-like files even when they are locally ignored.
        File.WriteAllText(Path.Combine(_source, ".engloop", ".env.local"), "not-a-secret");
        Assert.NotEqual(0, OverlayCommands.Execute(["pack", "--root", _source, "--output", _archive]));
        File.Delete(Path.Combine(_source, ".engloop", ".env.local"));
        var artifacts = new[] { ".engloop/incidents/IN001-result.md", ".specify/bugs/result/test.md", ".specify/assessments/result/decision.md" };
        foreach (var relative in artifacts)
        {
            var path = Path.Combine(_source, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, relative);
        }

        Assert.Equal(0, OverlayCommands.Execute(["pack", "--root", _source, "--output", _archive]));
        Assert.True(File.Exists(_archive));

        Clone(_target);
        Assert.Equal(0, OverlayCommands.Execute(["unpack", "--root", _target, "--input", _archive, "--repository-id", "overlay-test-repository"]));
        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _target]));
        Assert.Equal(string.Empty, Run("git", _target, "status", "--short").StandardOutput.Trim());
        AssertManifestsMatch(_source, _target);
        Assert.Equal("Private input", File.ReadAllText(Path.Combine(_target, privatePath)));
        Assert.False(File.Exists(Path.Combine(_target, "HANDOFF.md")));
        foreach (var relative in artifacts) Assert.Equal(relative, File.ReadAllText(Path.Combine(_target, relative)));
        Assert.Contains("sek 0.1.4", Run("dotnet", _target, "tool", "run", "sek", "--", "version").StandardOutput);

        // Existing overlay state is a collision; never merge/overwrite a second install.
        Assert.NotEqual(0, OverlayCommands.Execute(InstallArgs(_target, nupkg, extension)));

        Clone(_wrong);
        Assert.NotEqual(0, OverlayCommands.Execute(["unpack", "--root", _wrong, "--input", _archive, "--repository-id", "wrong-identity"]));
        var collision = Path.Combine(_wrong, "specs", "001-private work");
        Directory.CreateDirectory(collision);
        File.WriteAllText(Path.Combine(collision, "spec.md"), "unrelated spec");
        Assert.Equal(1, OverlayCommands.Execute(["unpack", "--root", _wrong, "--input", _archive, "--repository-id", "overlay-test-repository"]));
        Assert.Equal("overlay-unpack-collision:specs/001-private work", OverlayCommands.LastError);
        Assert.Equal("unrelated spec", File.ReadAllText(Path.Combine(collision, "spec.md")));
        Assert.False(Directory.Exists(Path.Combine(_wrong, ".engloop")));
        RemoveOverlay(_source);
        Assert.Equal(initial, File.ReadAllBytes(exclude));
        Assert.Equal("Private design input", File.ReadAllText(Path.Combine(_source, "HANDOFF.md")));
        Assert.Equal("?? HANDOFF.md", Run("git", _source, "status", "--short").StandardOutput.Trim());
    }

    [Fact]
    public void OverlayInstall_derivesIdentityFromGit_whenCallerSuppliesOnlyTheTargetRoot()
    {
        CreateRepository();
        var (nupkg, extension) = BuildArtifacts();
        InstallDriver(nupkg);

        Assert.Equal(0, OverlayCommands.Execute([
            "install", "--mode", "overlay", "--root", _source,
            "--sek-assets", SekAssets,
            "--tool-version", _version, "--tool-nupkg", nupkg, "--extension-archive", extension,
        ]));
        var manifestPath = Path.Combine(_source, ".engloop-overlay", "manifest.json");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        Assert.Equal("engloop-overlay", manifest.RootElement.GetProperty("ProductId").GetString());
        Assert.StartsWith("origin-", manifest.RootElement.GetProperty("RepositoryId").GetString(), StringComparison.Ordinal);

        Assert.Equal(0, OverlayCommands.Execute(["pack", "--root", _source, "--output", _archive]));
        Clone(_target);
        Assert.Equal(0, OverlayCommands.Execute(["unpack", "--root", _target, "--input", _archive]));
        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _target, "--mode", "all"]));

        var registered = "specs/001-private";
        Assert.Equal(0, OverlayCommands.Execute(["register", "--root", _target, "--directory", registered]));
        var spec = Path.Combine(_target, registered, "spec.md");
        Directory.CreateDirectory(Path.GetDirectoryName(spec)!);
        File.WriteAllText(spec, "Keep this private work");
        var localManifest = Path.Combine(_target, ".engloop-overlay", "manifest.json");
        var before = File.ReadAllBytes(localManifest);
        var next = BuildArtifacts(_nextVersion);
        string[] Upgrade(string archive) => ["upgrade", "--root", _target, "--mode", "overlay", "--tool-version", _nextVersion,
            "--tool-nupkg", next.Nupkg, "--extension-archive", archive, "--sek-assets", SekAssets];
        var old = OverlayArchive.ParseManifest(File.ReadAllText(localManifest));
        File.WriteAllText(localManifest, OverlayArchive.SerializeManifest(old with { ToolVersion = "0.0.1" }));
        Assert.Equal(1, OverlayCommands.Execute(Upgrade(next.Extension)));
        Assert.Equal("overlay-upgrade-installed-version-mismatch", OverlayCommands.LastError);
        File.WriteAllText(localManifest, OverlayArchive.SerializeManifest(old with {
            ManagedRoots = old.ManagedRoots.Except(["LEARNINGS.md"]).ToArray(),
            Files = old.Files.Where(file => file.RelativePath != "LEARNINGS.md").ToArray()
        }));
        Assert.Equal(1, OverlayCommands.Execute(Upgrade(next.Extension)));
        Assert.Equal("overlay-upgrade-conflict:LEARNINGS.md", OverlayCommands.LastError);
        File.WriteAllBytes(localManifest, before);
        Assert.Equal(1, OverlayCommands.Execute(Upgrade(extension)));
        Assert.Equal("overlay-extension-identity-mismatch", OverlayCommands.LastError);
        Assert.Equal(before, File.ReadAllBytes(Path.Combine(_target, ".engloop-overlay", "manifest.json")));
        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _target]));
        Assert.False(Directory.Exists(ToolCachePath(_nextVersion)));
        var privateFiles = new[] { ".engloop/incidents/IN001.md", ".engloop/postmortems/PM001.md", ".specify/bugs/one/assessment.md",
            ".specify/assessments/two/decision.md", ".github/skills/authored/SKILL.md", "scripts/local.ps1" };
        foreach (var path in privateFiles)
        {
            var full = Path.Combine(_target, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, "owner data: " + path);
        }
        var preserved = old.Files.Select(file => file.RelativePath).Concat(privateFiles)
            .Concat([".git/hooks/pre-commit", ".git/hooks/pre-push", ".git/info/exclude", ".engloop-overlay/manifest.json", "specs/001-private/spec.md"])
            .ToDictionary(path => path, path => OverlayArchive.Sha256File(Path.Combine(_target, path)));
        var invalid = Path.Combine(_work, "invalid-command.zip");
        File.Copy(next.Extension, invalid);
        using (var archive = ZipFile.Open(invalid, ZipArchiveMode.Update))
        {
            const string command = "commands/speckit.engloop.20-incident.md";
            var entry = archive.GetEntry(command)!;
            string body;
            using (var reader = new StreamReader(entry.Open())) body = reader.ReadToEnd();
            entry.Delete();
            using var writer = new StreamWriter(archive.CreateEntry(command).Open());
            writer.Write(body.Replace("send: true", "send: false"));
        }
        Assert.Equal(1, OverlayCommands.Execute([.. Upgrade(invalid), "--with-processes"]));
        Assert.Equal("overlay-invalid-installed-agents", OverlayCommands.LastError);
        foreach (var (path, hash) in preserved)
            Assert.Equal(hash, OverlayArchive.Sha256File(Path.Combine(_target, path)));
        Assert.False(File.Exists(Path.Combine(_target, ".github", "agents", "speckit.bug.test.agent.md")));
        Assert.False(Directory.Exists(Path.Combine(_target, ".specify", "extensions", "bug")));
        Assert.False(Directory.Exists(Path.Combine(_target, ".specify", "extensions", "assess")));
        Assert.False(File.Exists(Path.Combine(_target, ".engloop-overlay", "packages", Path.GetFileName(next.Nupkg))));
        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _target]));
        Assert.True(OverlayCommands.Execute(Upgrade(next.Extension)) == 0, OverlayCommands.LastError);
        Assert.Equal("Keep this private work", File.ReadAllText(spec));
        Assert.Equal(0, Run("git", _target, "check-ignore", "-q", "--", registered + "/spec.md").ExitCode);
        Assert.Equal(1, OverlayCommands.Execute(Upgrade(next.Extension)));
        Assert.Equal("overlay-upgrade-requires-newer-version", OverlayCommands.LastError);
    }

    [Fact]
    public void Unpack_rejectsOriginMismatch_beforeCreatingManagedPaths()
    {
        CreateRepository();
        var (nupkg, extension) = BuildArtifacts();
        InstallDriver(nupkg);
        var installExit = OverlayCommands.Execute(InstallArgs(_source, nupkg, extension));
        Assert.True(installExit == 0, OverlayCommands.LastError);
        Assert.Equal(0, OverlayCommands.Execute(["pack", "--root", _source, "--output", _archive]));

        Run("git", _work, "init", _wrong);
        ConfigureGit(_wrong);
        File.WriteAllText(Path.Combine(_wrong, "README.md"), "# other");
        Run("git", _wrong, "add", "README.md");
        Run("git", _wrong, "commit", "-m", "initial");
        Run("git", _wrong, "remote", "add", "origin", Path.Combine(_work, "other-origin.git"));

        Assert.NotEqual(0, OverlayCommands.Execute(["unpack", "--root", _wrong, "--input", _archive, "--repository-id", "overlay-test-repository"]));
        Assert.False(Directory.Exists(Path.Combine(_wrong, ".engloop")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CoexistHost_preservesExistingAgentFilesAndChainsExistingPrePushHook(bool trackHostMetadata)
    {
        CreateRepository();
        Run("specify", _source, "init", "--here", "--force", "--integration", "copilot", "--script", "ps",
            "--ignore-agent-tools", "--integration-options", "--commands --events false");

        var agents = Path.Combine(_source, ".github", "agents");
        Directory.CreateDirectory(agents);
        var trackedAgent = Path.Combine(agents, "existing.agent.md");
        var localAgent = Path.Combine(agents, "local.agent.md");
        File.WriteAllText(trackedAgent, "tracked existing agent\n");
        File.WriteAllText(localAgent, "local existing agent\n");
        var trackedBytes = File.ReadAllBytes(trackedAgent);
        var localBytes = File.ReadAllBytes(localAgent);

        var registry = Path.Combine(_source, ".specify", "extensions", ".registry");
        var extensionsYml = Path.Combine(_source, ".specify", "extensions.yml");
        Directory.CreateDirectory(Path.GetDirectoryName(registry)!);
        File.WriteAllText(registry, "{\"schema_version\":\"1.0\",\"extensions\":{\"existing\":{\"version\":\"1.0.0\",\"enabled\":true}}}");
        File.WriteAllText(extensionsYml, "schema_version: '1.0'\nextensions: []\n");
        var registryBytes = File.ReadAllBytes(registry);
        var extensionsYmlBytes = File.ReadAllBytes(extensionsYml);

        if (trackHostMetadata)
        {
            Run("git", _source, "add", trackedAgent, registry, extensionsYml);
        }
        else
        {
            Run("git", _source, "add", trackedAgent);
        }
        Run("git", _source, "commit", "-m", "existing agent host");
        Run("git", _source, "push");

        var prePush = Path.Combine(_source, ".git", "hooks", "pre-push");
        var lfsHook = "#!/bin/sh\ncommand -v git-lfs >/dev/null 2>&1 || { echo >&2 \"git-lfs missing\"; exit 2; }\ngit lfs pre-push \"$@\"\n";
        File.WriteAllText(prePush, lfsHook);
        var lfsHookBytes = File.ReadAllBytes(prePush);

        var (nupkg, extension) = BuildArtifacts();
        InstallDriver(nupkg);
        Assert.Equal(1, OverlayCommands.Execute([.. InstallArgs(_source, nupkg, extension, "coexist"), "--with-processes"]));
        Assert.Equal("overlay-processes-require-clean-host", OverlayCommands.LastError);
        var installExit = OverlayCommands.Execute(InstallArgs(_source, nupkg, extension, "coexist"));
        Assert.True(installExit == 0, OverlayCommands.LastError);

        Assert.Equal(trackedBytes, File.ReadAllBytes(trackedAgent));
        Assert.Equal(localBytes, File.ReadAllBytes(localAgent));
        if (trackHostMetadata)
        {
            Assert.Equal(registryBytes, File.ReadAllBytes(registry));
            Assert.Equal(extensionsYmlBytes, File.ReadAllBytes(extensionsYml));
        }
        Assert.True(File.Exists(Path.Combine(_source, ".github", "agents", "speckit.engloop.01-northstar.agent.md")));
        Assert.True(File.Exists(Path.Combine(_source, ".github", "prompts", "speckit.engloop.01-northstar.prompt.md")));
        Assert.Equal(lfsHookBytes, File.ReadAllBytes(prePush + ".elk-prior"));
        Assert.Equal(lfsHookBytes, File.ReadAllBytes(Path.Combine(_source, ".engloop-overlay", "hooks", "pre-push.before")));
        Assert.True(File.Exists(Path.Combine(_source, ".engloop-overlay", "hooks", "pre-commit.absent")));
        var wrapper = File.ReadAllText(prePush);
        Assert.Contains("ELK_OVERLAY_HOOK", wrapper);
        Assert.Contains("pre-push.elk-prior", wrapper);

        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _source, "--mode", "all"]));
        Assert.Equal(string.Empty, Run("git", _source, "ls-files", "--", ".github/agents/speckit.engloop.01-northstar.agent.md").StandardOutput.Trim());
        Assert.Equal(".github/agents/existing.agent.md", Run("git", _source, "ls-files", "--", ".github/agents/existing.agent.md").StandardOutput.Trim());

        Assert.Equal(0, OverlayCommands.Execute(["pack", "--root", _source, "--output", _archive]));
        Clone(_target);
        Run("specify", _target, "init", "--here", "--force", "--integration", "copilot", "--script", "ps",
            "--ignore-agent-tools", "--integration-options", "--commands --events false");
        var targetHook = Path.Combine(_target, ".git", "hooks", "pre-commit");
        var targetAgent = Path.Combine(_target, ".github", "agents", "existing.agent.md");
        var targetBytes = File.ReadAllBytes(targetAgent);
        const string targetPrior = "#!/bin/sh\nexit 0\n";
        File.WriteAllText(targetHook, targetPrior);
        Assert.True(OverlayCommands.Execute(["unpack", "--root", _target, "--input", _archive, "--repository-id", "overlay-test-repository"]) == 0,
            OverlayCommands.LastError);
        Assert.Equal(0, OverlayCommands.Execute(["verify", "--root", _target, "--mode", "all"]));
        RemoveOverlay(_target);
        Assert.Equal(targetPrior, File.ReadAllText(targetHook));
        Assert.False(File.Exists(Path.Combine(_target, ".git", "hooks", "pre-push")));
        Assert.Equal(targetBytes, File.ReadAllBytes(targetAgent));

        if (trackHostMetadata)
        {
            var next = BuildArtifacts(_nextVersion);
            Assert.True(OverlayCommands.Execute(["upgrade", "--mode", "overlay", "--root", _source, "--tool-version", _nextVersion,
                "--tool-nupkg", next.Nupkg, "--extension-archive", next.Extension, "--sek-assets", SekAssets]) == 0, OverlayCommands.LastError);
            Assert.Equal(registryBytes, File.ReadAllBytes(registry));
            Assert.Equal(extensionsYmlBytes, File.ReadAllBytes(extensionsYml));
        }
        var manifestPath = Path.Combine(_source, ".engloop-overlay", "manifest.json");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var token = $"REMOVE-OVERLAY:{manifest.RootElement.GetProperty("RepositoryId").GetString()}@{manifest.RootElement.GetProperty("BaseRevision").GetString()}";
        Assert.Equal(0, OverlayCommands.Execute(["remove", "--root", _source, "--confirm", token]));
        Assert.False(File.Exists(manifestPath));
        Assert.False(File.Exists(Path.Combine(_source, ".github", "agents", "speckit.engloop.01-northstar.agent.md")));
        Assert.Equal(trackedBytes, File.ReadAllBytes(trackedAgent));
        Assert.Equal(localBytes, File.ReadAllBytes(localAgent));
        if (trackHostMetadata)
        {
            Assert.Equal(registryBytes, File.ReadAllBytes(registry));
            Assert.Equal(extensionsYmlBytes, File.ReadAllBytes(extensionsYml));
        }
        Assert.Equal(lfsHookBytes, File.ReadAllBytes(prePush));
        Assert.False(File.Exists(prePush + ".elk-prior"));
    }

    private static void RemoveOverlay(string root)
    {
        var manifest = OverlayArchive.ParseManifest(File.ReadAllText(Path.Combine(root, ".engloop-overlay", "manifest.json")));
        var token = $"REMOVE-OVERLAY:{manifest.RepositoryId}@{manifest.BaseRevision}";
        Assert.True(OverlayCommands.Execute(["remove", "--root", root, "--confirm", token]) == 0, OverlayCommands.LastError);
    }

    private void CreateRepository()
    {
        Run("git", _work, "init", "--bare", _bare);
        Run("git", _work, "init", _source);
        ConfigureGit(_source);
        File.WriteAllText(Path.Combine(_source, "README.md"), "# Existing repository");
        Run("git", _source, "add", "README.md");
        Run("git", _source, "commit", "-m", "initial");
        Run("git", _source, "branch", "-M", "main");
        Run("git", _source, "remote", "add", "origin", _bare);
        Run("git", _source, "push", "-u", "origin", "main");
    }

    private (string Nupkg, string Extension) BuildArtifacts(string? version = null)
    {
        version ??= _version;
        Directory.CreateDirectory(_artifactDir);
        Run("dotnet", SourceRoot, "pack", "src/EngLoopKit.Tool/EngLoopKit.Tool.csproj", "-c", "Release", "-o", _artifactDir,
            "--artifacts-path", Path.Combine(_work, "build", version), "--nologo", "-m:1", "-p:PackageVersion=" + version);
        var nupkg = Directory.GetFiles(_artifactDir, "engloopkit." + version + ".nupkg").Single();
        var extension = Path.Combine(_artifactDir, "extension-" + version + ".zip");
        ZipFile.CreateFromDirectory(Path.Combine(SourceRoot, "extensions", "engloopkit"), extension, CompressionLevel.Optimal, includeBaseDirectory: false);
        using var archive = ZipFile.Open(extension, ZipArchiveMode.Update);
        var manifest = archive.GetEntry("extension.yml")!;
        string yaml;
        using (var reader = new StreamReader(manifest.Open())) yaml = reader.ReadToEnd();
        manifest.Delete();
        using var writer = new StreamWriter(archive.CreateEntry("extension.yml").Open());
        writer.Write(System.Text.RegularExpressions.Regex.Replace(yaml, "(?m)^  version: \"[^\"]+\"", $"  version: \"{version}\""));
        return (nupkg, extension);
    }

    private void InstallDriver(string nupkg)
    {
        Directory.CreateDirectory(_driver);
        var manifest = Path.Combine(_driver, ".config", "dotnet-tools.json");
        Directory.CreateDirectory(Path.GetDirectoryName(manifest)!);
        File.WriteAllText(manifest, "{\"version\":1,\"isRoot\":true,\"tools\":{}}");
        Assert.False(Directory.Exists(ToolCachePath(_version)));
        Run("dotnet", _driver, "tool", "install", "engloopkit", "--version", _version,
            "--add-source", Path.GetDirectoryName(nupkg)!, "--tool-manifest", manifest, "--no-cache");
        _ownsToolCache = true;
    }

    private string[] InstallArgs(string root, string nupkg, string extension, string hostMode = "clean") =>
    [
        "install", "--mode", "overlay", "--host-mode", hostMode, "--root", root,
        "--sek-assets", SekAssets,
        "--product-id", "overlay-test", "--repository-id", "overlay-test-repository",
        "--tool-version", _version, "--tool-nupkg", nupkg, "--extension-archive", extension,
    ];

    private void Clone(string destination)
    {
        Run("git", _work, "clone", "--branch", "main", _bare, destination);
        ConfigureGit(destination);
    }

    private static void ConfigureGit(string root)
    {
        Run("git", root, "config", "user.email", "overlay@example.invalid");
        Run("git", root, "config", "user.name", "Overlay Test");
    }

    private static string ToolCachePath(string version)
    {
        var global = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        return Path.Combine(global, "engloopkit", version);
    }

    private static ProcessResult Run(string file, string root, params string[] arguments) => Run(file, root, arguments, throwOnFailure: true);

    private static ProcessResult Run(string file, string root, string[] arguments, bool throwOnFailure)
    {
        var start = new ProcessStartInfo(file)
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        var result = new ProcessResult(process.ExitCode, stdout, stderr);
        if (throwOnFailure && result.ExitCode != 0)
        {
            throw new Xunit.Sdk.XunitException("Process failed: " + file + "\n" + stdout + "\n" + stderr);
        }
        return result;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "bundle.yml"))) directory = directory.Parent;
        Assert.True(directory is not null, "could not locate repository root");
        return directory!.FullName;
    }

    private static void AssertManifestsMatch(string source, string target)
    {
        using var sourceJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, ".engloop-overlay", "manifest.json")));
        using var targetJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(target, ".engloop-overlay", "manifest.json")));
        var sourceFiles = sourceJson.RootElement.GetProperty("Files").EnumerateArray().Select(file => (file.GetProperty("RelativePath").GetString(), file.GetProperty("Sha256").GetString())).OrderBy(value => value.Item1).ToArray();
        var targetFiles = targetJson.RootElement.GetProperty("Files").EnumerateArray().Select(file => (file.GetProperty("RelativePath").GetString(), file.GetProperty("Sha256").GetString())).OrderBy(value => value.Item1).ToArray();
        Assert.Equal(sourceFiles, targetFiles);
    }

    public void Dispose()
    {
        foreach (var version in new[] { _version, _nextVersion })
        {
            var path = ToolCachePath(version);
            var name = $"engloopkit.{version}.nupkg";
            var cached = Path.Combine(path, name);
            var produced = Path.Combine(_artifactDir, name);
            if (_ownsToolCache && File.Exists(cached) && File.Exists(produced)
                && File.ReadAllBytes(cached).SequenceEqual(File.ReadAllBytes(produced)))
                Directory.Delete(path, recursive: true);
        }
        if (Directory.Exists(_work))
        {
            try { Directory.Delete(_work, recursive: true); } catch { /* transient tool processes may hold a disposable test file */ }
        }
    }

    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}
