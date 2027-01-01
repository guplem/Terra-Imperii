using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// A player who pays for a later building always gets more. The reach is no gain here, because it only helps a wish.
public sealed class LaterBuildingTests
{
    // More of these alone is no gain: nobody feels that more flour waits in the mill. But less is worse.
    private static readonly string[] Unfelt = ["room for its own goods"];

    // Each number that a player can feel. More is always better.
    private static Dictionary<string, long> Gifts(BuildingKind kind)
    {
        var gifts = new Dictionary<string, long>
        {
            ["beds"] = kind.Home?.Beds ?? 0,
            ["comfort"] = kind.Home?.Comfort ?? 0,
            ["jobs"] = kind.Jobs,
            ["room"] = kind.ShelfLimit,
            ["room for builders"] = kind.ShelfLimitOf(Good.Wood),
            ["room for its own goods"] = kind.OutputLimit,
            ["plots"] = kind.Role == Role.Farm ? kind.MostPlots : 0,
            ["wheels"] = kind.Deck is { TakesWheels: true } ? 1 : 0,
            ["guests"] = kind.Guests?.Places ?? 0,
            ["joy of a guest"] = kind.Guests?.Joy ?? 0,
            ["length"] = kind.Deck?.Most ?? 0,
            ["places to practice"] = kind.Drill?.Places ?? 0,
            ["the best weapon"] = kind.Drill is { } drill ? GoodKinds.Weapons.Where(arm => drill.Made[arm] > 0).Max(arm => Weapons.Of(new(arm, 1, Good.None)).Power) : 0,
        };
        foreach (var recipe in kind.Recipes.Where(recipe => recipe.Work > 0 && !GoodKinds.IsArm(recipe.Out)))
        {
            gifts[$"output of {recipe.Out}"] = 1_000_000L * recipe.Amount * Math.Max(1, kind.Jobs) / recipe.Work;
        }
        return gifts;
    }

    public static TheoryData<Civilization, BuildingType, BuildingType> Pairs()
    {
        TheoryData<Civilization, BuildingType, BuildingType> pairs = [];
        foreach (var civilization in Enum.GetValues<Civilization>())
        {
            var people = PeopleKinds.Of(civilization);
            foreach (var role in Enum.GetValues<Role>())
            {
                foreach (var later in people.All(role))
                {
                    foreach (var simple in people.Alike(later).Where(type => people.Of(type).Stage < people.Of(later).Stage))
                    {
                        pairs.Add(civilization, simple, later);
                    }
                }
            }
        }
        return pairs;
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void A_later_building_gives_more_of_something_and_less_of_nothing(Civilization civilization, BuildingType simple, BuildingType later)
    {
        var people = PeopleKinds.Of(civilization);
        var (before, after) = (Gifts(people.Of(simple)), Gifts(people.Of(later)));
        // A log that burns longer is only a gain when the simple building has a fire too. A new need for wood is none.
        if (people.Of(simple).LogTicks > 0)
        {
            (before["ticks of a log"], after["ticks of a log"]) = (people.Of(simple).LogTicks, people.Of(later).LogTicks);
        }
        Assert.Contains(after, gift => gift.Value > before.GetValueOrDefault(gift.Key) && !Unfelt.Contains(gift.Key));
        Assert.DoesNotContain(after, gift => gift.Value < before.GetValueOrDefault(gift.Key));
    }

    // Two buildings with one role that no pair compares: they do other work, or both come at the same stage. A new one stops
    // here, so that somebody looks at it.
    [Fact]
    public void The_test_names_each_two_buildings_of_a_role_that_it_does_not_compare()
    {
        var compared = Pairs().Select(row => row.Data).ToHashSet();
        List<string> skipped = [];
        foreach (var civilization in Enum.GetValues<Civilization>())
        {
            var people = PeopleKinds.Of(civilization);
            foreach (var all in Enum.GetValues<Role>().Select(people.All))
            {
                // `SpecialStoreTests` compares a store for one kind of goods with the general one.
                skipped.AddRange(
                    from later in all.Index()
                    from simple in all.Take(later.Index)
                    where people.Of(later.Item).Keeps.SequenceEqual(people.Of(simple).Keeps)
                    where !compared.Contains((civilization, simple, later.Item)) && !compared.Contains((civilization, later.Item, simple))
                    select $"{civilization}: {simple} and {later.Item}, {(people.Alike(later.Item).Contains(simple) ? "same stage" : "other work")}");
            }
        }
        Assert.Equal([], skipped);
    }
}
