using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Knowledge;

/// <summary>What the knowledge makes better. Each gain is a number that the player can read, before and after.</summary>
public static class Gains
{
    /// <summary>The texts say "in ten minutes of work", and these are ten minutes of play.</summary>
    private const int TenMinutes = 600 * World.TicksPerSecond;

    /// <summary>The work of a normal adult in this time.</summary>
    private const int TenMinutesOfWork = 100 * TenMinutes;

    /// <summary>The number of this city in percent of the first one.</summary>
    public static int Percent(World world, int city, Gain gain)
    {
        if (gain == Gain.None || KnowledgeRules.Of(world, city) is not { } known)
        {
            return 100;
        }
        var all = 100;
        foreach (var item in known.Pieces.Items)
        {
            if (item.IsKnown && PieceKinds.Of(item.Piece) is var kind && kind.Gain == gain && IsFor(kind, Culture.Of(world, city)) && !Sleepers.IsHidden(world, city, item.Piece))
            {
                all += kind.Percent;
            }
        }
        return all;
    }

    /// <summary>
    /// The piece itself makes the work of these people better. Sometimes the building that it opens for them already has the gain in its
    /// row, and nothing counts two times.
    /// </summary>
    public static bool IsFor(PieceKind piece, Civilization people) => IsFor(piece.Gain, people) && !(piece.IsGainInBuilding && Books.Opens(people, piece).Count > 0);

    /// <summary>These people do the work that the gain makes better.</summary>
    public static bool IsFor(Gain gain, Civilization people) => PeopleKinds.Of(people) is var kind && gain switch
    {
        Gain.None => false,
        Gain.Grinding => kind.Maker(Good.Flour) is not null,
        Gain.Bread => kind.Maker(Good.Bread) is not null,
        Gain.Lessons => kind.All(Role.School).Count > 0,
        _ => true,
    };

    /// <summary>A number of the rules as this city has it.</summary>
    internal static int Of(World world, Entity thing, Gain gain, int number) =>
        number * Percent(world, Ownership.Of(world, thing), gain) / 100;

    /// <summary>The units of one batch in a workshop of this city. A better oven helps all that people bake.</summary>
    public static int Batch(World world, int city, Recipe recipe) =>
        recipe.Deed == Deed.Bake ? recipe.Amount * Percent(world, city, Gain.Bread) / 100 : recipe.Amount;

    /// <summary>
    /// The number that the player reads, with this many percent, for a city of these people. For work, it is what a normal adult does in ten minutes.
    /// </summary>
    /// <param name="gain">What gets better.</param>
    /// <param name="percent">The number of the city in percent of the first one.</param>
    /// <param name="people">The people of the city.</param>
    /// <param name="place">Where the work happens, when the text names the place. Without it, it is the simplest one.</param>
    public static int Shown(Gain gain, int percent, Civilization people, BuildingType? place = null)
    {
        // A text says "a store" and "a farm", so it means the usual ones and not a shelter, a granary or a small field.
        BuildingKind Best(Role role) => PeopleKinds.Of(people) is var kind && kind.Alike(kind.First(role)).ToArray() is [.., var last] ? kind.Of(last) : First(role);
        BuildingKind First(Role role) => PeopleKinds.Of(people).Of(PeopleKinds.Of(people).First(role));

        // Another people can make the good in another place. When nobody makes it, the shared row is the measure.
        Recipe Making(Good good, Role shared) =>
            ((place ?? PeopleKinds.Of(people).Maker(good)) is { } maker ? BuildingKinds.Of(maker, people).RecipeFor(good) : null) ?? BuildingKinds.Shared(BuildingKinds.Simplest(shared)).RecipeFor(good)!;
        // One batch can be more than one unit, such as two jars in a large bucket.
        (int Number, int Work) Pace(Recipe recipe) => (TenMinutesOfWork * recipe.Amount, recipe.Work);
        // The division comes last, so that the text and the rule agree.
        var (number, work) = gain switch
        {
            Gain.Sowing => (TenMinutes, ActionRules.SowTicks),
            Gain.Harvest => (TenMinutes, ActionRules.HarvestTicks),
            Gain.Chopping => (TenMinutesOfWork, Timber.Work(new(TreeKind.Broadleaf, 1000, 0))),
            Gain.Digging => Pace(Making(Good.Stone, Role.Stone)),
            Gain.Building => (TenMinutesOfWork, First(Role.Home).Work),
            Gain.Grinding => Pace(Making(Good.Flour, Role.Mill)),
            Gain.Water => Pace(Making(Good.Water, Role.Water)),
            Gain.Bread => (Making(Good.Bread, Role.Kitchen).Amount, 1),
            Gain.Shelves => (Best(Role.Store).ShelfLimit, 1),
            Gain.Barn => (Best(Role.Farm).OutputLimit, 1),
            Gain.LongLife => (LifeSystem.OldAge, 1),
            Gain.Lessons => (TenMinutesOfWork * Schools.Seats, First(Role.School).Recipe!.Work),
            Gain.FieldToolLife or Gain.ToolLife => (GoodKinds.Of(gain == Gain.ToolLife ? Good.StoneAxe : Good.StoneFieldTools).Tool!.Days, 1),
            _ => (0, 1),
        };
        return (int)((long)number * percent / (100L * work));
    }

    /// <summary>What makes a tool of this kind last longer.</summary>
    internal static Gain OfTool(ToolUse use) => use == ToolUse.Field ? Gain.FieldToolLife : Gain.ToolLife;

    internal static Gain OfWork(Deed deed) => deed switch
    {
        Deed.Sow => Gain.Sowing,
        Deed.Harvest => Gain.Harvest,
        Deed.Chop => Gain.Chopping,
        Deed.Dig => Gain.Digging,
        Deed.Build => Gain.Building,
        Deed.Grind => Gain.Grinding,
        Deed.DrawWater => Gain.Water,
        Deed.Teach => Gain.Lessons,
        _ => Gain.None,
    };
}
