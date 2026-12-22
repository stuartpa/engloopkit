using Sek.Modeling;

namespace Example;

public sealed class Reservations : ModelProgram
{
    public int Free { get; set; } = 2;

    [Rule("Slots.Reserve")]
    public void Reserve()
    {
        Require(Free > 0, "capacity exhausted", "capacity");
        Free--;
    }

    [Rule("Slots.Release")]
    public void Release()
    {
        Require(Free < 2, "nothing reserved", "empty");
        Free++;
    }

    [AcceptingCondition]
    public bool Available() => Free == 2;
}
