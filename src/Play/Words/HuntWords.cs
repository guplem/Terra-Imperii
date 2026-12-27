using Terra.Play.Sight;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Sight;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says which wild animals live near a place, and what a hunter gets.</summary>
public static class HuntWords
{
    /// <summary>The herds that the player knows: those of now, and those of the last look.</summary>
    public static IEnumerable<HerdTrack> Known(World world) => world.All<WildHerd>()
        .Where(item => Vision.Of(world).IsMapKnown || Herds.Knows(world, Ownership.FirstCity, item.Component))
        .Select(item => HerdTrack.Of(item.Component)).Concat(world.All<HerdTrack>().Select(item => item.Component));

    /// <summary>The known herds that the people of a camp with this door can reach.</summary>
    public static IReadOnlyList<HerdTrack> Near(World world, Position door) => [.. Known(world).Where(herd => IsNear(herd.Home, door))];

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

    /// <summary>How many live, and what the hunters leave.</summary>
    public static string State(World world, Texts texts, int id) => !world.TryGet<WildHerd>(new(id), out var herd) ? ""
        : texts[Herds.Spare(herd) > 0 ? "herd.state" : "herd.state.pair", texts[$"herd.count.{herd.Type}", Herds.Count(herd)], Herds.Young(herd)];
}
