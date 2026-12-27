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

    /// <summary>The known herds that the people of a camp with this door hunt: the walk is short, and no other city owns the land.</summary>
    public static IReadOnlyList<HerdTrack> Near(World world, Position door) => [.. Around(world, door).Where(Reaches(world, door))];

    /// <summary>In a straight line, so also across water and borders.</summary>
    private static HerdTrack[] Around(World world, Position door) => [.. Known(world).Where(herd => IsNear(herd.Home, door))];

    /// <summary>Asks for one place after the other if its people hunt this herd. The way goes from the herd, so the next place costs little.</summary>
    internal static Func<HerdTrack, bool> Reaches(World world, Position door)
    {
        // The pointer asks in each picture, and both read a world only once.
        var (borders, ways) = Readers.GetValue(world, _ => new(new(), new()));
        return herd => IsFree(world, borders, herd) && ways.Distance(world, Cell.Of(door), Cell.Of(herd.Home)) <= HuntRules.FarthestWay;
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
    public static string Counts(Texts texts, IEnumerable<HerdTrack> herds)
    {
        string[] kinds = [.. herds.GroupBy(herd => herd.Type).OrderBy(group => group.Key).Select(group => texts[$"herd.count.{group.Key}", group.Sum(herd => herd.Count)])];
        return kinds.Length < 2 ? string.Concat(kinds) : string.Join(", ", kinds[..^1]) + texts["and"] + kinds[^1];
    }

    /// <summary>For a plan of a camp and for its panel.</summary>
    internal static LandWord Land(World world, Texts texts, Building camp)
    {
        var (door, herds) = (camp.Entrance.Center, Near(world, camp.Entrance.Center));
        var counts = Counts(texts, herds);
        return herds.Count == 0 && Around(world, door).Length > 0 ? new(texts["land.game-away"], false, texts["land.game-away.brief"])
            : herds.Count == 0 ? new(texts["land.game-none"], false, texts["land.game-none.brief"])
            : herds.Any(herd => herd.Spare > 0) ? new(texts["land.game", counts], herds.Any(IsLarge), texts["land.game.brief", herds.DistinctBy(herd => herd.Type).Count() > 2 ? texts["herd.count.all", herds.Sum(herd => herd.Count)] : counts])
            : new(texts["land.game-few", counts], false, texts["land.game-few.brief"]);
    }

    /// <summary>One large animal is worth the way. A camp with only rabbits is fair.</summary>
    internal static bool IsLarge(HerdTrack herd) => herd.Spare > 0 && !HerdKinds.Of(herd.Type).Wild!.IsSmall;

    /// <summary>The key of the state of a camp that has no work, or null.</summary>
    internal static string? Idle(World world, Entity camp)
    {
        var door = world.Get<Building>(camp).Entrance.Center;
        var herds = Near(world, door);
        return herds.Count == 0 ? Around(world, door).Length > 0 ? "state.game-away" : "state.no-game" : herds.All(herd => herd.Spare == 0) ? "state.few-game" : null;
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
        return $"{texts[$"herd.count.{herd.Type}", Herds.Count(herd)]}{young}. {texts[Herds.Spare(herd) > 0 ? "herd.state" : $"herd.state.few.{herd.Type}"]}";
    }
}
