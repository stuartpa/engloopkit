using Xunit;

namespace EngLoopKit.Tests;

public sealed class CommandSurfaceTests
{
    private static readonly string Root = FindRepoRoot();
    private static readonly string CommandsDir = Path.Combine(Root, "extensions", "engloopkit", "commands");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "bundle.yml")))
        {
            dir = dir.Parent;
        }

        Assert.True(dir is not null, "could not locate repo root");
        return dir!.FullName;
    }

    [Fact]
    public void HandoffGraph_hasExact32Edges_withCampaignHappyMinuteAndDeadCode()
    {
        var edges = 0;

        foreach (var file in Directory.GetFiles(CommandsDir, "speckit.engloop.*.md", SearchOption.TopDirectoryOnly))
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var lines = File.ReadAllLines(file);

            var inHandoffs = false;
            var localEdges = new List<string>();
            foreach (var line in lines)
            {
                if (line.Trim() == "handoffs:")
                {
                    inHandoffs = true;
                    continue;
                }

                if (inHandoffs && line.Trim() == "---")
                {
                    break;
                }

                if (inHandoffs && line.TrimStart().StartsWith("agent:"))
                {
                    var target = line.Split(':', 2)[1].Trim();
                    localEdges.Add(target);
                    edges++;
                }

                if (inHandoffs && line.TrimStart().StartsWith("send:"))
                {
                    var trustedRepairContinuation = id == "speckit.engloop.20-incident"
                        && localEdges.LastOrDefault() == "speckit.engloop.21-postmortem"
                        || id == "speckit.engloop.21-postmortem"
                        && localEdges.LastOrDefault() == "speckit.engloop.22-repair";
                    Assert.Equal(trustedRepairContinuation ? "send: true" : "send: false", line.Trim());
                }

                if (inHandoffs)
                {
                    Assert.DoesNotContain("model:", line.Trim());
                }
            }

            if (id is "speckit.engloop.09-debugger-walk-thru" or "speckit.engloop.31-token-efficiency-implement" or "speckit.engloop.41-deadcode" or "speckit.engloop.42-learnings-pyramid" or "speckit.engloop.50-handoff-create" or "speckit.engloop.61-overlay-remove" or "speckit.engloop.70-six-pager-create" or "speckit.engloop.71-powerpnt-create" or "speckit.engloop.72-academic-paper-create" or "speckit.engloop.80-upgrade-elk")
            {
                Assert.Empty(localEdges);
            }

            if (id == "speckit.engloop.08-unittest")
            {
                Assert.Contains("speckit.engloop.09-debugger-walk-thru", localEdges);
                Assert.DoesNotContain("speckit.engloop.20-incident", localEdges);
                Assert.DoesNotContain("speckit.engloop.40-refactor-plan", localEdges);
                Assert.DoesNotContain("speckit.engloop.41-deadcode", localEdges);
                Assert.DoesNotContain("speckit.engloop.42-learnings-pyramid", localEdges);
            }

            if (id == "speckit.engloop.02-scaffold")
            {
                Assert.Contains("speckit.engloop.09-debugger-walk-thru", localEdges);
            }

            if (id == "speckit.engloop.30-token-efficiency-analyze")
            {
                Assert.Equal(["speckit.engloop.31-token-efficiency-implement"], localEdges);
            }

            if (id == "speckit.engloop.40-refactor-plan")
            {
                Assert.Equal("speckit.engloop.41-deadcode", localEdges[^1]);
            }

            if (id == "speckit.engloop.23-happy-minute")
            {
                Assert.Equal(["speckit.engloop.42-learnings-pyramid"], localEdges);
            }

            if (id == "speckit.engloop.21-postmortem")
            {
                Assert.Contains("ELK_TRUSTED_AUTOPILOT_REPAIR_CONTINUATION", File.ReadAllText(file), StringComparison.Ordinal);
                Assert.Equal(["speckit.engloop.22-repair", "speckit.engloop.42-learnings-pyramid"], localEdges);
            }

            if (id == "speckit.engloop.20-incident")
                Assert.Contains("ELK_TRUSTED_AUTOPILOT_POSTMORTEM_CONTINUATION", File.ReadAllText(file), StringComparison.Ordinal);

        }

        Assert.Equal(32, edges);
    }

    [Fact]
    public void OperationsCommands_distinguishMissingHooksFromActiveCollectorAndContinueEvidenceCapture()
    {
        var incident = File.ReadAllText(Path.Combine(CommandsDir, "speckit.engloop.20-incident.md"));
        var postmortem = File.ReadAllText(Path.Combine(CommandsDir, "speckit.engloop.21-postmortem.md"));
        var repair = File.ReadAllText(Path.Combine(CommandsDir, "speckit.engloop.22-repair.md"));
        Assert.Contains("## Missing Native Hooks", incident, StringComparison.Ordinal);
        Assert.Contains("audited operator-command", incident, StringComparison.Ordinal);
        Assert.Contains("Persist the new incident evidence before handing off", incident, StringComparison.Ordinal);
        Assert.Contains("`create_file`", incident, StringComparison.Ordinal);
        var postmortemContract = System.Text.RegularExpressions.Regex.Replace(postmortem, @"\s+", " ");
    Assert.Contains("When a native hook actually emits", postmortemContract, StringComparison.Ordinal);
    Assert.DoesNotContain("whether or not a hook emits", postmortemContract, StringComparison.Ordinal);
        Assert.Contains("For this active Stage 21 collector's protected operations, use `read`, `search`, and `vscode_askQuestions`", postmortemContract, StringComparison.Ordinal);
        Assert.Contains("Do not infer that this definition is the active agent merely because it was read.", postmortemContract, StringComparison.Ordinal);
        Assert.Contains("Separately explicit user authorization to maintain ELK in its own repository does not require downstream repair-source scope.", postmortemContract, StringComparison.Ordinal);
        Assert.Contains("is not an exception to an active hook denial.", postmortemContract, StringComparison.Ordinal);
        var repairContract = System.Text.RegularExpressions.Regex.Replace(repair, @"\s+", " ");
        Assert.Contains("Accepted repair routing/closure requires the `OPERATIONS_LEARNING_GUARD_ACTIVE mode=repair` and `OPERATIONS_LEARNING_SCOPE_ACTIVE mode=repair` hook markers.", repairContract, StringComparison.Ordinal);
        Assert.Contains("bind explicit inputs matching the selected PM's `RPIxxx learning contract` exactly", repairContract, StringComparison.Ordinal);
        Assert.Contains("do not invent rule IDs, acceptance paths, or PASS evidence.", repairContract, StringComparison.Ordinal);
        Assert.Contains("Stage 08 gates readiness and formal closure, not independently authorized repair deployment.", repairContract, StringComparison.Ordinal);
        Assert.Contains("nativeSession=false", postmortem, StringComparison.Ordinal);
        Assert.Contains("nativeSession=false", repair, StringComparison.Ordinal);
        Assert.Contains("never borrow a historical route", repair, StringComparison.Ordinal);
        Assert.Contains("An unrelated dirty worktree is not a deployment blocker", repair, StringComparison.Ordinal);
        Assert.Contains("The allocator treats the registry as a lower bound", postmortem, StringComparison.Ordinal);
    }

    [Fact]
    public void NorthStar_authoringSurface_usesTimelessDirectionAndStagePrerequisites()
    {
        var command = File.ReadAllText(Path.Combine(CommandsDir, "speckit.engloop.01-northstar.md"));
        var template = File.ReadAllText(Path.Combine(Root, "extensions", "engloopkit", "templates", "NORTHSTAR-template.md"));
        var prompt = File.ReadAllText(Path.Combine(Root, ".github", "prompts", "speckit.engloop.01-northstar.prompt.md"));

        Assert.Contains("timeless", command, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("## Staged capability", command, StringComparison.Ordinal);
        Assert.Contains("Stage N", command, StringComparison.Ordinal);
        Assert.Contains("Phase", command, StringComparison.Ordinal);
        Assert.Contains("separate planning artifacts", command, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("# <Repository> North Star", template, StringComparison.Ordinal);
        Assert.Contains("## Staged capability sequence", template, StringComparison.Ordinal);
        Assert.Contains("### Stage 1", template, StringComparison.Ordinal);
        Assert.Contains("Do not use `Phase`", template, StringComparison.Ordinal);
        Assert.Contains("schedules, tasks, milestones", template, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("timeless North Star", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Stage N", prompt, StringComparison.Ordinal);
    }
}
