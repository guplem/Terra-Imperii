using Terra.Sim.Goods;

namespace Terra.Sim.Citizens;

/// <summary>The two hands of a person: at most one load, and at most one tool.</summary>
/// <param name="Load">The good of the load, or None.</param>
/// <param name="Amount">The units of the load.</param>
/// <param name="Tool">The tool or the shield, or None.</param>
/// <param name="ToolHome">The number of the workplace where the tool belongs, or 0 for a tool of nobody.</param>
public sealed record Hands(Good Load, int Amount, Good Tool, int ToolHome = 0)
{
    public static Hands Empty { get; } = new(Good.None, 0, Good.None);

    public bool HasTool => GoodKinds.IsTool(Tool);

    public bool HasShield => GoodKinds.IsShield(Tool);

    /// <summary>The weapon that is ready, or None. It is a load of one hand, so its owner can carry nothing else.</summary>
    public Good Weapon => GoodKinds.IsWeapon(Load) ? Load : Good.None;

    /// <summary>The tool hangs in the belt, because the load needs both hands.</summary>
    public bool HasToolInBelt => HasTool && GoodKinds.Of(Load).Hands == 2;

    public int Free => Math.Max(0, 2 - (Tool != Good.None ? 1 : 0) - GoodKinds.Of(Load).Hands);

    public int Weight => (GoodKinds.Of(Load).Weight * Amount) + GoodKinds.Of(Tool).Weight;

    public int Holds(Good good) => IsAside(good) ? (good == Tool ? 1 : 0) : good == Load ? Amount : 0;

    /// <summary>
    /// The units of the good that this person can add now. A second load of another good never fits.
    /// A person can always lift one unit, so a weak person is slow but not useless.
    /// </summary>
    public int Room(Good good, int mostWeight)
    {
        var kind = GoodKinds.Of(good);
        if (IsAside(good))
        {
            return Tool == Good.None && Free > 0 ? 1 : 0;
        }
        if (Load != Good.None && Load != good)
        {
            return 0;
        }
        // A tool goes into the belt when the load needs both hands. A shield does not.
        if (Load == Good.None && (HasTool ? 2 : Free) < kind.Hands)
        {
            return 0;
        }
        var lift = Math.Max(Amount == 0 ? 1 : 0, (mostWeight - Weight) / kind.Weight);
        return Math.Clamp(lift, 0, kind.MostInLoad - Amount);
    }

    // These have their own place, beside the load.
    private static bool IsAside(Good good) => GoodKinds.IsTool(good) || GoodKinds.IsShield(good);

    public Hands With(Good good, int change)
    {
        if (IsAside(good))
        {
            return this with { Tool = change > 0 ? good : Good.None, ToolHome = 0 };
        }
        var amount = Amount + change;
        return amount == 0 ? this with { Load = Good.None, Amount = 0 } : this with { Load = good, Amount = amount };
    }
}
