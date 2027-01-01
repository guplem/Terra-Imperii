using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says what a thing of the land gives, when it gives more, and where its goods go.</summary>
public static class WildWords
{
    // The people of a camp go this far, in millimetres.
    private const int Reach = 100_000;

    /// <summary>The state of this moment, such as "Empty. The berries come back next summer".</summary>
    public static string State(World world, Texts texts, int id)
    {
        if (!world.TryGet<Wild>(new(id), out var wild))
        {
            return "";
        }
        if (WildRules.Left(wild, world.Now) > 0)
        {
            return texts[$"wild.{wild.Type}.now"];
        }
        if (WildRules.NextHarvest(wild, world.Now) is not { } next)
        {
            return "";
        }

        // A bush can be ripe again in the same season.
        var isSoon = wild.Kind.IsRipe(Clock.SeasonOf(world.Now)) && next - world.Now < 2 * Calendar.TicksPerDay;
        return wild.Kind.Comes == Regrowth.EachYear && !isSoon
            ? texts[$"wild.back.{Clock.SeasonOf(next)}"]
            : next - world.Now < Calendar.TicksPerDay / 4 ? texts["wild.back.soon"] : texts["wild.back.day", CityWords.HowLong(texts, (int)((next - world.Now) * 100 / Calendar.TicksPerDay))];
    }

    /// <summary>The people of this camp find nothing on their ways now.</summary>
    internal static bool HasNothingNear(World world, Entity camp)
    {
        var door = world.Get<Building>(camp).Entrance.Center;
        return !world.All<Wild>().Any(item => WildRules.Left(item.Component, world.Now) > 0
            && world.Get<Position>(item.Entity) is var at && Math.Abs(at.X - door.X) < Reach && Math.Abs(at.Z - door.Z) < Reach);
    }

    /// <summary>How much of each good the camp finds. A good that is not there stays as a pale 0.</summary>
    public static GoodLine Row(World world, Texts texts, IReadOnlyList<WildSource> sources) =>
        new(texts["land.gather.row"], [.. WildKinds.Goods.OrderBy(good => GoodKinds.Of(good).Meal != null).Select(good =>
        {
            var now = sources.Where(source => source.Good == good).Sum(source => source.Now);
            var season = Clock.SeasonOf(world.Now);
            // Only another season needs its name: what was picked today is back soon.
            var waiting = sources.Where(source => source.Good == good && source.Back is { } back && Clock.SeasonOf(back) != season).ToArray();
            var number = now > 0 || waiting.Length == 0 ? $"{now}" : texts[$"land.row.{Clock.SeasonOf(waiting.Min(source => source.Back!.Value))}", waiting.Sum(source => source.Later)];
            return new GoodSign(good, texts[$"good.{good}"], number) { IsPale = now == 0 };
        })]);

    /// <summary>The most important thing about the land of a gatherers' camp.</summary>
    internal static LandWord Land(Texts texts, IReadOnlyList<WildSource> sources, Good lacking)
    {
        LandWord Say(string key, bool isGood) => new(texts[key], isGood, texts[$"{key}.brief"]);
        if (sources.Count == 0 && lacking == Good.None)
        {
            return Say("land.wild-none", false);
        }
        var wanted = sources.Where(source => lacking == Good.None || source.Good == lacking).ToArray();
        var found = wanted.Any(source => source.Now > 0) ? "has" : wanted.Length > 0 ? "later" : "lacks";
        return Say(lacking == Good.None ? $"land.gather.{found}" : $"land.gather.{found}.{lacking}", found == "has");
    }

    /// <summary>What one unit of a food does for a person, such as "One feeds a person for half a day", or an empty text.</summary>
    public static string Worth(Texts texts, Good good) => Needs.FoodIn(good) switch
    {
        0 => "",
        var food => texts[(food * 4 / Needs.FoodPerDay) switch { 0 or 1 => "goods.feeds.quarter", 2 => "goods.feeds.half", _ => "goods.feeds.day" }],
    };

    /// <summary>
    /// Where the goods of a gatherer go when nothing changes: the own site, or else the nearest store with room. It is null when
    /// no place takes them.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="good">The good.</param>
    /// <param name="from">Where it grows.</param>
    /// <param name="site">The site where the gatherer works, or null.</param>
    public static Entity? PlaceFor(World world, Good good, Position from, Entity? site = null)
    {
        long Far(Entity place)
        {
            var door = world.Get<Building>(place).Entrance.Center;
            long dx = door.X - from.X;
            long dz = door.Z - from.Z;
            return (dx * dx) + (dz * dz);
        }
        return site is { } own && Storage.Room(world, own, good) > 0 ? own : world.Ours<Stock>().Select(item => item.Entity)
            .Where(place => Storage.Room(world, place, good) > 0 && Storage.IsStore(world, place))
            .OrderBy(Far).ThenBy(place => place.Id)
            .Select(place => (Entity?)place).FirstOrDefault();
    }

    /// <summary>The name of the work, for the keys of the texts.</summary>
    internal static string Work(World world, Errand errand) =>
        world.TryGet<Wild>(new(errand.To), out var wild) ? $"Gather.{wild.Type}" : "Gather";
}
