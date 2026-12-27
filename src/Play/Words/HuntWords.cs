using System.Runtime.CompilerServices;
using Terra.Play.Sight;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says which wild animals live near a place, and what a hunter gets.</summary>
public static class HuntWords
{
    private static readonly ConditionalWeakTable<World, Tuple<Territory, Ways>> Readers = [];

    /// <summary>The herds that the player knows: those of now, and those of the last look.</summary>
    public static IEnumerable<HerdTrack> Known(World world) => world.All<WildHerd>()
        .Where(item => Herds.Knows(world, Ownership.FirstCity, item.Component))
        .Select(item => HerdTrack.Of(item.Component)).Concat(world.All<HerdTrack>().Select(item => item.Component));

    /// <summary>The known herds that the people of a camp with this door hunt: on land that is not of another city, and on this side of the water.</summary>
    public static IReadOnlyList<HerdTrack> Near(World world, Position door)
    {
        var herds = Known(world).Where(herd => IsNear(herd.Home, door)).ToArray();
        if (herds.Length == 0)
        {
            return herds;
        }
        // The pointer asks in each picture, and both read a world only once.
        var (borders, ways) = Readers.GetValue(world, _ => new(new(), new()));
        return [.. herds.Where(herd => IsFree(world, borders, herd) && ways.CanReach(world, Cell.Of(door), Cell.Of(herd.Home)))];
    }

    /// <summary>The herd lives on land of nobody, or on ours.</summary>
    internal static bool IsFree(World world, Territory borders, HerdTrack herd) => borders.At(world, Cell.Of(herd.Home)) is null or Ownership.FirstCity;

    internal static bool IsNear(Position home, Position door)
    {
        long dx = home.X - door.X;
        long dz = home.Z - door.Z;
        return (dx * dx) + (dz * dz) <= (long)HuntRules.Near * HuntRules.Near;
    }

    /// <summary>Such as "8 deer and 12 rabbits".</summary>
    public static string Counts(Texts texts, IEnumerable<HerdTrack> herds) => string.Join(texts["and"], herds.GroupBy(herd => herd.Type)
        .OrderBy(group => group.Key).Select(group => texts[$"herd.count.{group.Key}", group.Sum(herd => herd.Count)]));

    /// <summary>For a plan of a camp and for its panel.</summary>
    internal static LandWord Land(World world, Texts texts, Building camp)
    {
        var herds = Near(world, camp.Entrance.Center);
        var counts = Counts(texts, herds);
        return herds.Count == 0 ? new(texts["land.game-none"], false, texts["land.game-none.brief"])
            : herds.Any(herd => herd.Spare > 0) ? new(texts["land.game", counts], herds.Any(IsLarge), texts["land.game.brief", counts])
            : new(texts["land.game-few", counts], false, texts["land.game-few.brief"]);
    }

    /// <summary>One large animal is worth the way. A camp with only rabbits is fair.</summary>
    internal static bool IsLarge(HerdTrack herd) => herd.Spare > 0 && !HerdKinds.Of(herd.Type).Wild!.IsSmall;

    /// <summary>The key of the state of a camp that has no work, or null.</summary>
    internal static string? Idle(World world, Entity camp)
    {
        var herds = Near(world, world.Get<Building>(camp).Entrance.Center);
        return herds.Count == 0 ? "state.no-game" : herds.All(herd => herd.Spare == 0) ? "state.few-game" : null;
    }

    /// <summary>The name of the work, for the keys of the texts.</summary>
    internal static string Work(World world, Errand errand) => world.TryGet<WildHerd>(new(errand.To), out var herd) ? $"Hunt.{herd.Type}" : "Hunt";

    /// <summary>"About 7 of 10 throws hit", for a person with this spear.</summary>
    public static string Chance(World world, Texts texts, int person, Good spear) =>
        texts["hunt.hits", (HuntRules.Hits(spear, world.Get<Sim.Citizens.Skills>(new(person))) + 5) / 10];

    /// <summary>How many live, what the hunters leave, and how to hunt them.</summary>
    public static string State(World world, Texts texts, int id)
    {
        if (!world.TryGet<WildHerd>(new(id), out var herd))
        {
            return "";
        }
        var young = Herds.Young(herd) > 0 ? texts["herd.young", Herds.Young(herd)] : "";
        return $"{texts[$"herd.count.{herd.Type}", Herds.Count(herd)]}{young}. {texts[Herds.Spare(herd) > 0 ? "herd.state" : "herd.state.few"]}";
    }
}
