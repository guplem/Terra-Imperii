using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Tests.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Families;

public sealed class GrowthTests
{
    private static GrowthPart[] Missing(IReadOnlyList<GrowthNeed> needs) => [.. needs.Where(need => !need.IsMet).Select(need => need.Part)];

    [Theory]
    [InlineData(2, 80, 20, 5)]
    [InlineData(1, 80, 20, 5, GrowthPart.Beds)]
    [InlineData(2, 5, 20, 5, GrowthPart.Food)]
    [InlineData(2, 80, 3, 5, GrowthPart.Wood)]
    [InlineData(2, 80, 20, -5, GrowthPart.Mood)]
    [InlineData(1, 5, 1, -5, GrowthPart.Beds, GrowthPart.Food, GrowthPart.Wood, GrowthPart.Mood)]
    public void Each_missing_condition_of_a_new_family_has_a_name(int huts, int bread, int wood, int mood, params GrowthPart[] missing)
    {
        var (town, _) = Hamlet(huts, 2, (Good.Bread, bread), (Good.Wood, wood));
        town.Run(1);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Set(person, new Mood(mood, MoodReasons.None));
        }
        Assert.Equal([GrowthPart.Beds, GrowthPart.Food, GrowthPart.Wood, GrowthPart.Mood], Growth.Families(town.World).Select(need => need.Part));
        Assert.Equal(missing, Missing(Growth.Families(town.World)));
    }

    [Fact]
    public void A_birth_needs_one_couple_that_has_everything()
    {
        var (town, store) = Hamlet(2, 0, (Good.Bread, 80), (Good.Wood, 20));
        town.Settler(20, 35);
        Assert.Equal([GrowthPart.Couple], Missing(Growth.Births(town.World)));
        var full = town.Couple(24, 35);
        for (var i = 0; i < 3; i++)
        {
            town.Child(26 + i, 36, 5 + i, full);
        }
        town.Run(1);
        Assert.Equal((GrowthPart.Beds, full.Woman.Id), Growth.Births(town.World).Where(need => !need.IsMet).Select(need => (need.Part, need.Person)).Single());

        // The couple with a bed is sad, and the happy couple has no bed. So nobody has a child.
        var (woman, man) = town.Couple(30, 35);
        town.Run(100);
        town.World.Set(man, new Mood(-5, MoodReasons.None));
        town.World.Set(woman, new Mood(5, MoodReasons.None));
        Assert.Equal((GrowthPart.Mood, woman.Id), Growth.Births(town.World).Where(need => !need.IsMet).Select(need => (need.Part, need.Person)).Single());
        town.World.Set(man, new Mood(5, MoodReasons.None));
        Assert.Empty(Missing(Growth.Births(town.World)));
        town.World.Set(store, Stock.Empty);
        Assert.Equal([GrowthPart.Food], Missing(Growth.Births(town.World)));
    }

    // Beds are free, and nobody comes for a season. Then one person comes, says why, and goes on.
    [Fact]
    public void A_traveller_comes_after_a_season_with_free_beds_stops_at_the_store_and_goes_away()
    {
        var (town, store) = Hamlet(4, 2, (Good.Bread, 80), (Good.Wood, 20));
        Culture.Settle(town.World, Civilization.Egypt);
        Keep(town, store, Day - 100);
        Assert.Empty(town.World.All<Traveller>());
        Keep(town, store, 420);
        var (person, traveller) = Assert.Single(town.World.All<Traveller>());

        // The story of a life would say that this person came to the city.
        Assert.False(town.World.Has<Life>(person));
        Assert.Equal((GrowthPart.Wood, false), (traveller.Reason, traveller.Speaks(town.World)));
        Assert.NotEqual(Ownership.FirstCity, Ownership.Of(town.World, person));
        // Only a birth adds somebody to the city.
        Assert.Equal((4 + CityLog.Of(town.World, Ownership.FirstCity).Born, Civilization.Egypt), (town.People(), Culture.OfThing(town.World, person)));
        for (var i = 0; !town.World.Get<Traveller>(person).Speaks(town.World); i++)
        {
            Assert.True(i < 2_000);
            Keep(town, store, 1);
        }
        var door = town.World.Get<Building>(store).Entrance.Center;
        var at = town.World.Get<Position>(person);

        // Beside the door and not on it, because the carriers and the messengers stand there, and the player must see who speaks.
        Assert.InRange(Math.Abs(at.X - door.X) + Math.Abs(at.Z - door.Z), 3_000, 8_000);
        Keep(town, store, Traveller.Stands - 10);
        Assert.True(town.World.Get<Traveller>(person).Speaks(town.World));
        Assert.False(Clock.IsNight(town.World.Now));
        Keep(town, store, 2_500);
        Assert.False(town.World.Has<Position>(person));
    }

    // The walk to the store can take 2,000 ticks, and nobody can see a traveller who speaks in the dark.
    [Fact]
    public void A_traveller_begins_early_enough_to_speak_by_day()
    {
        var (town, store) = Hamlet(0, 2, (Good.Bread, 80));
        Keep(town, store, 1_000, 0);
        for (var i = 0; i < 3; i++)
        {
            town.Building(BuildingType.Hut, 22 + (i * 5), 44, 2);
        }
        for (var i = 0; town.World.All<Traveller>().Count == 0; i++)
        {
            Assert.True(i < 2 * Day);
            Keep(town, store, 1, 0);
        }
        Assert.InRange(Clock.TimeOfDay(town.World.Now), 0, Clock.NightStart - Traveller.Stands - 2_000);
    }

    // For a moment nobody could come. That starts the season again, but it does not end the rest of two seasons.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_next_traveller_comes_two_days_later_at_the_earliest(bool isInterrupted)
    {
        var (town, store) = Hamlet(4, 2, (Good.Bread, 80));
        for (var i = 0; town.World.All<Traveller>().Count == 0; i++)
        {
            Assert.True(i < 2 * Day);
            Keep(town, store, 1, 0);
        }
        var (first, came) = (town.World.All<Traveller>()[0].Entity, town.World.Now);
        if (isInterrupted)
        {
            var doors = Shun(town);
            Keep(town, store, 900, 0);
            town.World.Destroy(doors);
        }
        while (town.World.Now < came + (2 * Day) - 1_000)
        {
            Keep(town, store, 100, 0);
            Assert.DoesNotContain(town.World.All<Traveller>(), item => item.Entity != first);
        }
        for (var i = 0; town.World.All<Traveller>().Count == 0; i++)
        {
            Assert.True(i < 2 * Day);
            Keep(town, store, 100, 0);
        }
    }

    // The player had some minutes to repair it while the traveller was on the way.
    [Theory]
    [InlineData(1, GrowthPart.Food)]
    [InlineData(200, null)] // Enough also when a family came in the meantime
    public void A_traveller_says_what_is_missing_at_the_store_and_not_what_was_missing_before(int bread, GrowthPart? reason)
    {
        var (town, _) = Hamlet(4, 2, (Good.Bread, bread), (Good.Wood, 40));
        town.WaitUntil(2 * Traveller.Stands);
        var person = town.Person(34, 40);
        town.World.Set(person, new Owner(person.Id));
        town.World.Set(person, new Traveller(GrowthPart.Wood, SmallTown.At(1, 1), town.World.Now));
        town.Until(() => town.World.Get<Traveller>(person).Stood >= 0 || town.World.Get<Traveller>(person).Reason != GrowthPart.Wood, 400);
        var traveller = town.World.Get<Traveller>(person);
        Assert.Equal((reason is not null, reason ?? GrowthPart.Wood), (traveller.Speaks(town.World), traveller.Reason));
    }

    [Theory]
    [InlineData(1, 5, false)] // No bed is free
    [InlineData(4, 20, false)] // Nothing is missing
    [InlineData(4, 5, true)] // The neighbor keeps its doors closed
    public void No_traveller_comes_without_a_reason(int huts, int wood, bool isShunned)
    {
        var (town, store) = Hamlet(huts, 2, (Good.Bread, 80), (Good.Wood, wood));
        if (isShunned)
        {
            Shun(town);
        }
        for (var i = 0; i < 15; i++)
        {
            Keep(town, store, 600, wood);
            Assert.Empty(town.World.All<Traveller>());
        }
    }

    // The store has the same goods again and again, so only the wood is missing.
    private static void Keep(SmallTown town, Entity store, int ticks, int wood = 5)
    {
        for (var i = 0; i < ticks; i++)
        {
            if (town.World.Now % 50 == 0)
            {
                town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, wood))));
            }
            foreach (var (person, _) in town.World.All<Mood>())
            {
                town.World.Set(person, new Mood(5, MoodReasons.None));
            }
            town.World.Tick();
        }
    }

    private static Entity Shun(SmallTown town)
    {
        var city = town.World.Create();
        town.World.Set(city, new City("Veii", SmallTown.At(5, 5)));
        town.World.Set(town.Settler(5, 5), new Owner(city.Id));
        var doors = town.World.Create();
        town.World.Set(doors, new Relation(city.Id, Ownership.FirstCity, RelationReasons.None, Stance.Closed, 0, 0));
        return doors;
    }
}
