using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using EngLoopKit.Tool;
using Xunit;

namespace EngLoopKit.Tests;

/// <summary>Failure fixtures for the exact v2 command/prompt surface validator.</summary>
public sealed class ToolSurfaceFailureTests : IDisposable
{
    private static readonly string SourceRoot = FindRepoRoot();
    private readonly string _root = Path.Combine(Path.GetTempPath(), "engloopkit-surface-" + Guid.NewGuid().ToString("N"));

    public ToolSurfaceFailureTests() => Directory.CreateDirectory(_root);

    [Fact]
    public void ValidateCommands_rejectsMissingDirectoryAndCommandSetDrift()
    {
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));

        CopyCommandSurface();
        File.Delete(Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.01-northstar.md"));
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));

        CopyCommandSurface();
        File.WriteAllText(Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.99-extra.md"), "---\nname: speckit.engloop.99-extra\ntools: []\nagents: []\nhandoffs: []\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));
    }

    [Theory]
    [InlineData("speckit.engloop.01-northstar.md", "---\nname: wrong\ntools: [read]\nagents: [Explore]\nhandoffs: []\n---\n")]
    [InlineData("speckit.engloop.02-scaffold.md", "---\nname: speckit.engloop.02-scaffold\ninfer: true\ntools: [read, search, edit, execute, web]\nagents: []\nhandoffs: []\n---\n")]
    [InlineData("speckit.engloop.03-architect.md", "no frontmatter")]
    public void ValidateCommands_rejectsMalformedIdentityOrForbiddenFields(string file, string replacement)
    {
        CopyCommandSurface();
        File.WriteAllText(Path.Combine(_root, "extensions", "engloopkit", "commands", file), replacement);
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));
    }

    [Fact]
    public void ValidateCommands_rejectsMissingOrEmptyNames()
    {
        CopyCommandSurface();
        var commands = Path.Combine(_root, "extensions", "engloopkit", "commands");
        var stage02 = Path.Combine(commands, "speckit.engloop.02-scaffold.md");
        File.WriteAllText(stage02, File.ReadAllText(stage02).Replace("name: speckit.engloop.02-scaffold", "# name removed", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));

        CopyCommandSurface();
        File.WriteAllText(stage02, File.ReadAllText(stage02).Replace("name: speckit.engloop.02-scaffold", "name:", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));
    }

    [Fact]
    public void ValidateCommands_rejectsLegacySurfaceAndMissingRequiredHandoffs()
    {
        CopyCommandSurface();
        var commands = Path.Combine(_root, "extensions", "engloopkit", "commands");
        File.WriteAllText(Path.Combine(commands, "speckit.engloopkit.legacy.md"), "legacy");
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));

        File.Delete(Path.Combine(commands, "speckit.engloopkit.legacy.md"));
        var stage20 = Path.Combine(commands, "speckit.engloop.20-incident.md");
        var stageText = File.ReadAllText(stage20);
        var headerEnd = stageText.IndexOf("\n---", 4, StringComparison.Ordinal);
        var header = stageText[..headerEnd];
        var body = stageText[headerEnd..];
        header = System.Text.RegularExpressions.Regex.Replace(header, "(?ms)^handoffs:\r?\n.*$", string.Empty);
        File.WriteAllText(stage20, header + body);
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));
    }

    [Theory]
    [InlineData("tools: [read]")]
    [InlineData("agents: []")]
    [InlineData("hooks: {}")]
    [InlineData("target: vscode")]
    [InlineData("user-invocable: false")]
    public void ValidateCommands_rejectsHostRestrictions(string restriction)
    {
        CopyCommandSurface();
        var path = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.02-scaffold.md");
        var text = File.ReadAllText(path).Replace("user-invocable: true", restriction.StartsWith("user-",
            StringComparison.Ordinal) ? restriction : "user-invocable: true\n" + restriction, StringComparison.Ordinal);
        File.WriteAllText(path, text);
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));
    }

    [Fact]
    public void ValidateCommands_rejectsTerminalHandoffs()
    {
        CopyCommandSurface();
        var commands = Path.Combine(_root, "extensions", "engloopkit", "commands");
        var stage31 = Path.Combine(commands, "speckit.engloop.31-token-efficiency-implement.md");
        File.WriteAllText(stage31, File.ReadAllText(stage31).Replace("\n---", "\nhandoffs: []\n---", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));

        CopyCommandSurface();
        var stage42 = Path.Combine(commands, "speckit.engloop.42-learnings-pyramid.md");
        File.WriteAllText(stage42, File.ReadAllText(stage42).Replace("\n---", "\nhandoffs: []\n---", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateCommands(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsPromptAndHandoffViolations()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var prompts = Path.Combine(_root, ".github", "prompts");
        File.Delete(Path.Combine(prompts, "speckit.engloop.01-northstar.prompt.md"));
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        var prompt = Path.Combine(prompts, "speckit.engloop.02-scaffold.prompt.md");
        File.WriteAllText(prompt, "---\nagent: speckit.engloop.02-scaffold\ntools: [execute]\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        var stage20 = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.20-incident.md");
        var original = File.ReadAllText(stage20);
        Assert.Contains("send: true", original, StringComparison.Ordinal);
        File.WriteAllText(stage20, original.Replace("send: true", "send: false", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsMissingDirectoriesAndSurfaceCountDrift()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var agents = Path.Combine(_root, ".github", "agents");
        var prompts = Path.Combine(_root, ".github", "prompts");

        Directory.Delete(agents, recursive: true);
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        Directory.Delete(prompts, recursive: true);
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        var extraAgent = Path.Combine(agents, "speckit.engloop.99-extra.agent.md");
        File.WriteAllText(extraAgent, "---\nname: extra\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
        File.Delete(extraAgent);

        var extraPrompt = Path.Combine(prompts, "speckit.engloop.99-extra.prompt.md");
        File.WriteAllText(extraPrompt, "---\nagent: extra\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsMalformedWrongAgentAndModelOverride()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var prompts = Path.Combine(_root, ".github", "prompts");
        var prompt = Path.Combine(prompts, "speckit.engloop.03-architect.prompt.md");
        File.WriteAllText(prompt, "not frontmatter");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        File.WriteAllText(prompt, "---\nagent: speckit.engloop.02-scaffold\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        var stage20 = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.20-incident.md");
        var original = File.ReadAllText(stage20);
        Assert.Contains("send: true", original, StringComparison.Ordinal);
        File.WriteAllText(stage20, original.Replace("send: true", "send: true\n    model: forbidden", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsMissingPromptAgentAndWrongHandoffCount()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var prompt = Path.Combine(_root, ".github", "prompts", "speckit.engloop.04-refactor.prompt.md");
        File.WriteAllText(prompt, "---\n# agent absent\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        File.WriteAllText(prompt, "---\nagent:\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        var stage20 = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.20-incident.md");
        var text = File.ReadAllText(stage20);
        var headerEnd = text.IndexOf("\n---", 4, StringComparison.Ordinal);
        var header = text[..headerEnd];
        header = System.Text.RegularExpressions.Regex.Replace(header, "(?ms)^handoffs:\r?\n.*$", string.Empty);
        File.WriteAllText(stage20, header + text[headerEnd..]);
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        text = File.ReadAllText(stage20);
        File.WriteAllText(stage20, text.Replace("send: false", "# send absent", StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsMissingSpecificPromptAndMalformedHandoffShape()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var prompts = Path.Combine(_root, ".github", "prompts");
        File.Delete(Path.Combine(prompts, "speckit.engloop.01-northstar.prompt.md"));
        File.WriteAllText(Path.Combine(prompts, "speckit.engloop.99-extra.prompt.md"), "---\nagent: speckit.engloop.99-extra\n---\n");
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        CopyPromptSurface(overwrite: true);
        var stage20 = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.20-incident.md");
        var text = File.ReadAllText(stage20);
        var headerEnd = text.IndexOf("\n---", 4, StringComparison.Ordinal);
        File.WriteAllText(stage20, text[..headerEnd].Replace("handoffs:", "handoffs: invalid", StringComparison.Ordinal) + text[headerEnd..]);
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void Program_dispatchesEveryValidatorEndpoint()
    {
        Assert.Equal(0, Program.Main(["validate", "root", "--root", SourceRoot]));
        Assert.Equal(0, Program.Main(["validate", "config", "--root", SourceRoot]));
        Assert.Equal(0, Program.Main(["validate", "commands", "--root", SourceRoot]));
        Assert.Equal(0, Program.Main(["validate", "learnings", "--root", SourceRoot]));
        Assert.Equal(0, Program.Main(["validate", "installation", "--root", SourceRoot]));
        Assert.Equal(0, Program.Main(["validate", "agent-surfaces", "--root", SourceRoot]));
        Assert.Equal(1, Program.Main(["validate", "incident-context", "--root", SourceRoot]));
        Assert.Equal(1, Program.Main(["validate", "postmortem-learning", "--root", SourceRoot]));
        Assert.Equal(1, Program.Main(["validate", "repair-learning", "--root", SourceRoot]));
        Assert.Equal(2, Program.Main(["validate", "agent-entry", "--root", SourceRoot]));
        Assert.Equal(0, Program.Main(["validate", "agent-entry", "--stage", "speckit.engloop.20-incident", "--root", SourceRoot]));
    }

    [Theory]
    [InlineData("complete", 0)]
    [InlineData("no-review", 1)]
    [InlineData("stale-review", 1)]
    [InlineData("intended-gap", 1)]
    [InlineData("source-changed", 1)]
    [InlineData("report-changed", 1)]
    [InlineData("missing-test-evidence", 1)]
    [InlineData("missing-reviewer", 1)]
    [InlineData("unclassified", 1)]
    [InlineData("mixed-coverage", 1)]
    [InlineData("old-schema", 1)]
    [InlineData("failed-run", 1)]
    [InlineData("empty-inventory", 1)]
    [InlineData("unconfigured", 1)]
    [InlineData("missing-assembly", 1)]
    [InlineData("changed-suite", 1)]
    [InlineData("missing-source", 1)]
    public void Reachability_requiresCurrentReviewOfEveryUnreachedPath(string scenario, int expected)
    {
        string Write(string relative, string text)
        {
            var path = Path.Combine(_root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
            return path;
        }

        static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
        const string suite = "tests/ModelProgramTests.csproj";
        const string source = "src/Logic.cs";
        const string report = ".engloop/out/functional-coverage-test/coverage.json";
        Write("NORTHSTAR.md", "Test fixture");
        Write("LEARNINGS.md", "Test fixture");
        Write(".engloop/config.json", """
            {
                "schemaVersion": "2.0", "productId": "fixture",
                "artifactRoot": ".engloop", "transientOutputRoot": ".engloop/out", "northstarPath": "NORTHSTAR.md",
                "moduleInventory": [{"id": "logic", "path": "src/Logic.csproj"}],
                "coverageInputs": {"functionalGenerated": "tests/ModelProgramTests.csproj"}
            }
            """);
        Write("src/Logic.csproj", "<Project/>");
        var sourceFile = Write(source, "internal class Logic {}");
        var suiteSource = Write(Path.ChangeExtension(suite, ".cs"), "internal class GeneratedTests {}");
        var coverage = new JsonObject
        {
            ["Logic.dll"] = new JsonObject
            {
                [sourceFile] = JsonNode.Parse("""
                    {"Logic":{"Run":{"Lines":{"1":1,"2":0},"Branches":[{"Line":2,"Offset":0,"EndOffset":1,"Path":0,"Ordinal":0,"Hits":0}]},"Guard":{"Lines":{"3":0},"Branches":[]}},"Logic/<>c":{"Generated":{"Lines":{"4":0},"Branches":[]}}}
                    """)
            }
        };
        var reportFile = Write(report, coverage.ToJsonString());
        Write(".engloop/out/cov002-functional.json", JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0", coverageScope = "generated-suite-only", verdict = "functional-pass",
            suite, generatedSourceSha256 = Hash(suiteSource), coverageJson = report, coverageJsonSha256 = Hash(reportFile),
            productionSourceSha256 = new Dictionary<string, string> { [source] = Hash(sourceFile) },
        }));

        string[] command = ["validate", "reachability", "--root", _root];
        Assert.Equal(1, Program.Main(command));
        using var inventory = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, ".engloop/out/unreached-paths.json")));
        var group = Assert.Single(inventory.RootElement.GetProperty("groups").EnumerateArray());
        Assert.Equal("Logic", group.GetProperty("type").GetString());
        Assert.Equal(new[] { "member:Generated|line:4", "member:Guard|line:3", "member:Run|branch:2:0:1:0:0", "member:Run|line:2" },
            group.GetProperty("paths").EnumerateArray().Select(path => path.GetString()));
        if (scenario != "no-review")
        {
            Write(".engloop/coverage/reachability-disposition.json", JsonSerializer.Serialize(new
            {
                schemaVersion = "1.0",
                reviews = new[] { new
                {
                    id = group.GetProperty("id").GetString(),
                    pathSetSha256 = scenario == "stale-review" ? "obsolete" : group.GetProperty("pathSetSha256").GetString(),
                    disposition = scenario == "intended-gap" ? "intended-gap" : "reviewed-direct-only",
                    rationale = scenario == "unclassified" ? "" : "Caller-owned fixture branch not exposed by the generated entry point.",
                    reviewer = scenario == "missing-reviewer" ? "" : "fixture",
                    testEvidence = scenario == "missing-test-evidence" ? null : new[] { Path.ChangeExtension(suite, ".cs") },
                    authorityPath = "NORTHSTAR.md",
                } },
            }));
        }
        if (scenario == "source-changed") File.AppendAllText(sourceFile, "\n// changed");
        if (scenario == "report-changed") File.AppendAllText(reportFile, " ");
        if (scenario == "missing-assembly") Write("src/Logic.csproj", "<Project><AssemblyName>Other</AssemblyName></Project>");
        var evidencePath = Path.Combine(_root, ".engloop/out/cov002-functional.json");
        var evidence = JsonNode.Parse(File.ReadAllText(evidencePath))!;
        if (scenario == "mixed-coverage") evidence["coverageScope"] = "combined";
        if (scenario == "old-schema") evidence["schemaVersion"] = "0.9";
        if (scenario == "failed-run") evidence["verdict"] = "functional-fail";
        if (scenario is "empty-inventory" or "unconfigured")
        {
            var configPath = Path.Combine(_root, ".engloop/config.json");
            var config = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
            if (scenario == "empty-inventory") config["moduleInventory"] = new JsonArray();
            else config.Remove("coverageInputs");
            File.WriteAllText(configPath, config.ToJsonString());
        }
        if (scenario == "changed-suite") evidence["suite"] = "tests/other.csproj";
        if (scenario == "missing-source") evidence["productionSourceSha256"]!.AsObject().Remove(source);
        File.WriteAllText(evidencePath, evidence.ToJsonString());
        Assert.Equal(expected, Program.Main(command));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsStageEightOperationsHandoff()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var stage08 = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.08-unittest.md");
        var text = File.ReadAllText(stage08);
        var marker = "handoffs:";
        var insertion = "handoffs:\n  - label: Forbidden\n    agent: speckit.engloop.20-incident\n    prompt: forbidden\n    send: false";
        File.WriteAllText(stage08, text.Replace(marker, insertion, StringComparison.Ordinal));
        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsWrongTargetWithUnchangedEdgeCount()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var analysis = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.30-token-efficiency-analyze.md");
        var text = File.ReadAllText(analysis);
        File.WriteAllText(analysis, text.Replace(
            "agent: speckit.engloop.31-token-efficiency-implement",
            "agent: speckit.engloop.04-refactor",
            StringComparison.Ordinal));

        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsHandoffMappingWithoutAgent()
    {
        CopyCommandSurface();
        CopyPromptSurface();
        var incident = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.20-incident.md");
        var text = File.ReadAllText(incident);
        File.WriteAllText(incident, text.Replace(
            "agent: speckit.engloop.21-postmortem",
            "target: speckit.engloop.21-postmortem",
            StringComparison.Ordinal));

        Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));
    }

    [Fact]
    public void ValidateAgentSurfaces_rejectsHooksAndHostSpecificTargets()
    {
        CopyCommandSurface();
        CopyPromptSurface(overwrite: true);
        Assert.Equal(0, ValidationCommands.ValidateAgentSurfaces(["--root", _root]));

        var agent = Path.Combine(_root, ".github", "agents", "speckit.engloop.21-postmortem.agent.md");
        var source = Path.Combine(_root, "extensions", "engloopkit", "commands", "speckit.engloop.21-postmortem.md");
        foreach (var (path, content, diagnostic) in new[]
        {
            (agent, "hooks:\n  SessionStart:\n    - type: command\n      command: dotnet tool run engloopkit validate agent-entry --stage speckit.engloop.21-postmortem --root .\n", "forbidden-agent-hooks"),
            (source, "hooks:\n  SessionStart:\n    - type: command\n      command: dotnet tool run engloopkit validate agent-entry --stage speckit.engloop.21-postmortem --root .\n", "forbidden-agent-hooks"),
            (agent, "target: vscode\n", "forbidden-agent-target"),
            (source, "target: vscode\n", "forbidden-agent-target"),
            (agent, "tools: [read]\n", "forbidden-agent-allowlist"),
            (agent, "agents: []\n", "forbidden-agent-allowlist"),
        })
        {
            CopyCommandSurface();
            CopyPromptSurface(overwrite: true);
            var text = File.ReadAllText(path).Replace("\r\n", "\n");
            File.WriteAllText(path, text.Replace("handoffs:\n", content + "handoffs:\n", StringComparison.Ordinal));

            var error = new StringWriter();
            var original = Console.Error;
            Console.SetError(error);
            try { Assert.Equal(1, ValidationCommands.ValidateAgentSurfaces(["--root", _root])); }
            finally { Console.SetError(original); }
            Assert.Contains(diagnostic + ":speckit.engloop.21-postmortem", error.ToString(), StringComparison.Ordinal);
        }
    }

    private void CopyCommandSurface()
    {
        CopyDirectory(Path.Combine(SourceRoot, "extensions"), Path.Combine(_root, "extensions"), overwrite: true);
    }

    private void CopyPromptSurface(bool overwrite = false)
    {
        CopyDirectory(Path.Combine(SourceRoot, ".github", "prompts"), Path.Combine(_root, ".github", "prompts"), overwrite);
        CopyDirectory(Path.Combine(SourceRoot, ".github", "agents"), Path.Combine(_root, ".github", "agents"), overwrite);
    }

    private static void CopyDirectory(string source, string destination, bool overwrite)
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
            File.Copy(file, target, overwrite);
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "bundle.yml")))
        {
            dir = dir.Parent;
        }

        Assert.True(dir is not null, "could not locate repository root");
        return dir!.FullName;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
