using Terra.Sim.Citizens;
using Terra.Sim.Goods;

namespace Terra.Sim.Combat;

/// <summary>One row of the table of weapons.</summary>
/// <param name="Reach">The way from the middle of one body to the middle of the other one, in millimetres.</param>
/// <param name="Power">The health that a good blow of a normal adult takes. A healthy person has 1,000.</param>
/// <param name="Effort">The breath that a blow costs.</param>
/// <param name="Attacks">The movements that the weapon allows.</param>
public sealed record Weapon(int Reach, int Power, int Effort, params Attack[] Attacks)
{
    /// <summary>It throws a stone, and does not touch the other person.</summary>
    public bool IsThrown { get; init; }

    /// <summary>All movements of a sword are also for a tool and for the hands, which are shorter by this.</summary>
    public int Shorter { get; init; }

    /// <summary>The hands can hold a long weapon so much nearer to its point.</summary>
    public int Slides { get; init; }
}

public static class Weapons
{
    private static readonly Weapon Spear = new(2_300, 135, 110, Attack.ThrustSpear, Attack.CutRightSpear, Attack.CutLeftSpear, Attack.CutDownSpear) { Slides = 900 };

    // A pole with a hard point and no head of iron. It is a little shorter.
    private static readonly Weapon HardenedSpear = Spear with { Reach = 2_100, Power = 122, Shorter = 200, Slides = 750 };

    // It is light, because it must fly.
    private static readonly Weapon HuntingSpear = HardenedSpear with { Power = 105 };
    private static readonly Weapon Sword = new(1_700, 153, 100, Attack.CutRight, Attack.CutLeft, Attack.CutDown, Attack.Thrust);

    // Good pebbles lie everywhere, so a slinger never runs out of them.
    private static readonly Weapon Sling = new(30_000, 110, 90, Attack.Sling) { IsThrown = true };

    // An axe is heavy, and nobody made it for this.
    private static readonly Weapon Tool = new(1_500, 77, 140, Attack.CutDown, Attack.CutRight, Attack.CutLeft) { Shorter = 100 };
    private static readonly Weapon Fists = new(1_200, 36, 70, Attack.CutRight, Attack.CutLeft) { Shorter = 400 };

    /// <summary>What the person fights with now: the weapon, else the tool, else the bare hands.</summary>
    public static Weapon Of(Hands hands) => hands.Weapon switch
    {
        Good.Spear => Spear,
        Good.Sword => Sword,
        Good.Sling => Sling,
        Good.HardenedSpear => HardenedSpear,
        _ when GoodKinds.Of(hands.Tool).Tool is { Use: ToolUse.Spear } => HuntingSpear,
        _ => hands.HasTool ? Tool : Fists,
    };
}
