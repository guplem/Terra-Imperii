using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Work;

namespace Terra.Play.Build;

/// <summary>
/// What a building gives more than the simpler one of the same role, in at most eight words and the name of that one. Where
/// both give the same, there is no sentence: a player must never pay for a promise.
/// </summary>
public static class Advantage
{
    private const int MostForPeople = 2;

    /// <summary>The sentence, or null.</summary>
    public static string? Of(World world, Texts texts, Design design, BuildingKind kind)
    {
        var people = Culture.PeopleOf(world);
        if (Simple(people, design.Type) is not { } simple)
        {
            return null;
        }
        var before = people.Of(simple);
        var name = texts[$"the.{simple}"];
        if (kind.Keeps is [var group, ..])
        {
            var good = GoodKinds.All.First(kind.Stores);
            return texts["better.than", texts[$"better.room.{group}", BuildingCards.Room(world, kind.ShelfLimitOf(good)) - RoomOf(world, before, good)], name];
        }
        if (kind.Deck is { TakesWheels: true } && before.Deck is { TakesWheels: false })
        {
            return texts["better.wheels", name];
        }
        // Who lives there or comes there feels two things at once. Of all others, one is enough: the card has a row for the jobs.
        string[] forPeople = [.. ForPeople(world, texts, kind, before).OfType<string>().Take(MostForPeople)];
        return forPeople.Length > 0 ? texts["better.than", texts.List(forPeople), name]
            : ForGoods(world, texts, kind, before) is var (words, isTimes) ? texts[isTimes ? "better.as" : "better.than", words, name]
            : null;
    }

    /// <summary>
    /// The building that a player has instead: the last simpler one of the same role. A special store is beside the general one of
    /// its own stage, and never beside another special one.
    /// </summary>
    internal static BuildingType? Simple(PeopleKind people, BuildingType type) => people.All(BuildingKinds.RoleOf(type))
        .Where(other => other != type && people.Of(other).Keeps.Count == 0 && people.Of(other).Stage < people.Of(type).Stage + (people.Of(type).Keeps.Count > 0 ? 1 : 0))
        .Select(other => (BuildingType?)other).LastOrDefault();

    // The rack of the tools in a general store does not grow.
    private static int RoomOf(World world, BuildingKind store, Good good) => GoodKinds.IsTool(good) ? store.ShelfLimitOf(good) : BuildingCards.Room(world, store.ShelfLimitOf(good));

    private static IEnumerable<string?> ForPeople(World world, Texts texts, BuildingKind kind, BuildingKind before)
    {
        var mood = (kind.Home?.Comfort ?? 0) - (before.Home?.Comfort ?? 0);
        var joy = (kind.Guests?.Joy ?? 0) - (before.Guests?.Joy ?? 0);
        var beds = (kind.Home?.Beds ?? 0) - (before.Home?.Beds ?? 0);
        var visitors = BuildingCards.Users(world, kind) - BuildingCards.Users(world, before);
        // The mood comes first, because "than" fits to a number of beds and not to "+20".
        return
        [
            mood > 0 ? texts["better.mood", mood] : joy > 0 ? texts["better.joy", joy] : null,
            beds > 0 ? texts["better.beds", beds] : null,
            visitors > 0 ? texts["better.visitors", visitors] : null,
            BestArm(kind) > BestArm(before) ? texts["better.arms"] : null,
            BestTool(before) is > 0 and var old && BestTool(kind) > old ? texts["better.tools"] : null,
        ];

        static int BestTool(BuildingKind kind) => kind.Recipes.Max(recipe => (int?)GoodKinds.Of(recipe.Out).Tool?.Speed) ?? 0;
        static int BestArm(BuildingKind kind) => kind.Drill is not { } drill ? 0
            : GoodKinds.Weapons.Where(arm => drill.Made[arm] > 0).Max(arm => Weapons.Of(new(arm, 1, Good.None)).Power);
    }

    // The words, and if they say how many times: "twice as much water" goes on with "as".
    private static (string Words, bool IsTimes)? ForGoods(World world, Texts texts, BuildingKind kind, BuildingKind before)
    {
        if (kind.Role == Role.Farm && kind.MostPlots > before.MostPlots)
        {
            return (texts["better.harvest", kind.MostPlots - before.MostPlots], false);
        }
        if (More(world, kind, before) is (var good, var percent and > 0))
        {
            return percent == 100 ? (texts["better.twice", texts[$"good.{good}"]], true) : (texts["better.output", percent, texts[$"good.{good}"]], false);
        }
        if (BuildingCards.Room(world, kind.ShelfLimit) - BuildingCards.Room(world, before.ShelfLimit) is var room and > 0)
        {
            return (texts["better.room", room], false);
        }
        if (Shops.Jobs(world, kind, Ownership.FirstCity) - Shops.Jobs(world, before, Ownership.FirstCity) is var jobs and > 0)
        {
            return (texts[texts.Has($"better.jobs.{kind.Role}") ? $"better.jobs.{kind.Role}" : "better.jobs", jobs], false);
        }
        if (!WorkFire.IsNeeded(kind) || before.LogTicks <= 0 || kind.LogTicks <= before.LogTicks)
        {
            return null;
        }
        var saved = 100 - (before.LogTicks * 100 / kind.LogTicks);
        return saved == 50 ? (texts["better.half"], true) : (texts["better.fire", saved], false);
    }

    // The good of which all its workers together make more than those of the other one, and how many percent more. The work at
    // a second job is a gain of the job, so it does not count for the good.
    private static (Good Good, long Percent)? More(World world, BuildingKind kind, BuildingKind before)
    {
        if (kind.Recipe is not { Out: not Good.None } now || before.RecipeFor(now.Out) is not { } old)
        {
            return null;
        }
        var share = Batch(now) * old.Work * 100 / (Batch(old) * now.Work);
        return (now.Out, share - 100);

        long Batch(Recipe recipe) => Gains.Batch(world, Ownership.FirstCity, recipe);
    }
}
