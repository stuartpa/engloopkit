using Sek.Modeling;

namespace EngLoopKit.Model;

/// <summary>
/// Independent behavioral model of ordered EngLoop v2. It deliberately does not import
/// or call the SUT's transition table. The model holds interacting delivery, readiness,
/// incident, repair, learning and stewardship facts, so generated negative tests are
/// derived from real guards rather than hand-authored assertions.
/// </summary>
public sealed class LoopModel : ModelProgram
{
    public enum Cursor
    {
        Initial,
        Northstar,
        Scaffold,
        Architecture,
        Refactor,
        Model,
        Explore,
        Validate,
        Disposition,
        Ready,
        ScanPending,
        Incident,
        Postmortem,
        Repair,
    }

    public Cursor Current { get; set; } = Cursor.Initial;
    // An incident may interrupt setup without consuming its next delivery step.
    public Cursor Setup { get; set; } = Cursor.Initial;
    public bool IncidentMitigated { get; set; }
    public bool LearningPending { get; set; }
    public bool DirectionChangePending { get; set; }
    public bool DirectionRefactorRequired { get; set; }
    public bool ArchitectureImpactPending { get; set; }
    public bool DirectionConsulted { get; set; }
    public bool LearningsConsulted { get; set; }
    public bool PostmortemLearningValidated { get; set; }
    public bool RepairLearningValidated { get; set; }

    [Rule("Loop.Northstar")]
    public void Northstar()
    {
        Require(Setup == Cursor.Initial || DirectionChangePending, "Northstar starts a repository or follows a direction-changing scan");
        var directionBranch = DirectionChangePending;
        Current = Cursor.Northstar;
        Setup = Cursor.Northstar;
        IncidentMitigated = false;
        PostmortemLearningValidated = false;
        RepairLearningValidated = false;
        DirectionChangePending = false;
        DirectionRefactorRequired = directionBranch;
    }

    [Rule("Loop.Scaffold")]
    public void Scaffold()
    {
        Require(Setup == Cursor.Northstar, "Scaffold follows Northstar for a new product");
        Current = Cursor.Scaffold;
        Setup = Cursor.Scaffold;
        IncidentMitigated = false;
        PostmortemLearningValidated = false;
        RepairLearningValidated = false;
    }

    [Rule("Loop.Architect")]
    public void Architect()
    {
        Require(Current == Cursor.Scaffold || (ArchitectureImpactPending && (Current == Cursor.Northstar || (Current == Cursor.ScanPending && !DirectionChangePending))), "Architect follows scaffold or an architecture-impacting branch");
        Current = Cursor.Architecture;
        Setup = Cursor.Scaffold;
    }

    [Rule("Loop.Refactor")]
    public void Refactor()
    {
        Require(Current == Cursor.Architecture || Current == Cursor.Repair || (Current == Cursor.Northstar && (ArchitectureImpactPending || DirectionRefactorRequired)), "Refactor follows a governed delivery or repair branch");
        Current = Cursor.Refactor;
        Setup = Cursor.Scaffold;
        DirectionChangePending = false;
        ArchitectureImpactPending = false;
        DirectionRefactorRequired = false;
    }

    [Rule("Loop.Model")]
    public void Model()
    {
        Require(Current == Cursor.Refactor || Current == Cursor.Validate, "Model follows implementation or a model-gap branch");
        Current = Cursor.Model;
    }

    [Rule("Loop.Explore")]
    public void Explore()
    {
        Require(Current == Cursor.Model || Current == Cursor.Validate, "Explore follows Model or a generation-gap branch");
        Current = Cursor.Explore;
    }

    [Rule("Loop.Validate")]
    public void Validate()
    {
        Require(Current == Cursor.Explore || Current == Cursor.Disposition, "Validate follows exploration or residue deletion");
        Current = Cursor.Validate;
    }

    [Rule("Loop.UnitTest")]
    public void UnitTest()
    {
        Require(Current == Cursor.Validate || Current == Cursor.Disposition, "UnitTest requires current functional validation");
        Current = Current == Cursor.Validate ? Cursor.Disposition : Cursor.Ready;
        if (Current == Cursor.Ready)
        {
            DirectionConsulted = false;
            LearningsConsulted = false;
            PostmortemLearningValidated = false;
            RepairLearningValidated = false;
        }
    }

    [Rule("Loop.ConsultDirection")]
    public void ConsultDirection()
    {
        Require(!DirectionConsulted, "Direction consultation is recorded once per ready revision");
        DirectionConsulted = true;
    }

    [Rule("Loop.ConsultLearnings")]
    public void ConsultLearnings()
    {
        Require(!LearningsConsulted, "Learning consultation is recorded once per ready revision");
        LearningsConsulted = true;
    }

    [Rule("Loop.ValidatePostmortemLearning")]
    public void ValidatePostmortemLearning()
    {
        Require(Current == Cursor.Incident && IncidentMitigated, "Postmortem learning validation requires mitigation");
        Require(!PostmortemLearningValidated, "Postmortem learning validation is recorded once");
        PostmortemLearningValidated = true;
    }

    [Rule("Loop.ValidateRepairLearning")]
    public void ValidateRepairLearning()
    {
        Require(Current == Cursor.Postmortem, "Repair learning validation requires a Postmortem");
        Require(!RepairLearningValidated, "Repair learning validation is recorded once");
        RepairLearningValidated = true;
    }

    [Rule("Loop.Incident")]
    public void Incident(bool actualDemand)
    {
        Require(actualDemand, "Incident requires user demand", "incident-missing-demand");
        // A new report has no previous PM or routing authority.
        Current = Cursor.Incident;
        DirectionRefactorRequired = false;
        if (!DirectionChangePending) ArchitectureImpactPending = false;
        IncidentMitigated = false;
        PostmortemLearningValidated = false;
        RepairLearningValidated = false;
    }

    [Rule("Loop.Mitigate")]
    public void Mitigate()
    {
        Require(Current == Cursor.Incident && !IncidentMitigated, "Mitigation requires an open incident");
        IncidentMitigated = true;
    }

    [Rule("Loop.Postmortem")]
    public void Postmortem(bool selectedStabilizedSet)
    {
        Require(Current == Cursor.Incident && IncidentMitigated, "Postmortem completion requires mitigation");
        Require(selectedStabilizedSet, "Postmortem requires a selected incident set");
        Require(DirectionConsulted, "Postmortem requires current North Star consultation");
        Require(LearningsConsulted, "Postmortem requires Learnings Pyramid consultation");
        Require(PostmortemLearningValidated, "Postmortem requires validated pyramid disposition and provenance");
        Current = Cursor.Postmortem;
        LearningPending = true;
        IncidentMitigated = false;
        PostmortemLearningValidated = false;
    }

    [Rule("Loop.Repair")]
    public void Repair(bool repairItemDemand)
    {
        Require(Current == Cursor.Postmortem, "Repair follows Postmortem with a repair item");
        Require(repairItemDemand, "Repair requires a concrete repair item");
        Require(RepairLearningValidated, "Repair requires current Rule IDs and executable-gate acceptance");
        Current = Cursor.Repair;
        Setup = Cursor.Scaffold;
        RepairLearningValidated = false;
    }

    [Rule("Loop.RefactorScan")]
    public void RefactorScan(bool capacity, bool directionChange, bool architectureImpact)
    {
        Require(Current == Cursor.Ready, "RefactorScan starts from a ready product");
        Require(capacity, "RefactorScan requires explicit stewardship capacity");
        DirectionChangePending = directionChange;
        ArchitectureImpactPending = architectureImpact;
        if (directionChange || architectureImpact)
        {
            Current = Cursor.ScanPending;
        }
    }

    [Rule("Loop.LearningsPyramid")]
    public void LearningsPyramid(bool capacity)
    {
        Require(capacity, "LearningsPyramid requires explicit stewardship capacity");
        Require(LearningPending, "LearningsPyramid requires accepted learning refresh demand");
        LearningPending = false;
    }

    [AcceptingCondition]
    public bool Accepting() => Current == Cursor.Ready || Current == Cursor.Disposition || Current == Cursor.Incident || Current == Cursor.Postmortem;
}
