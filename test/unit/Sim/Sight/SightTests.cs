using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Sight;

public sealed class SightTests
{
    private const int Ours = Ownership.FirstCity;
    private static readonly Vision Explore = new(IsMapKnown: false, HasFog: true);

    private static View At(SmallTown town, int c, int r, int viewer = Ours) => Sights.Of(town.World, viewer, SmallTown.At(c, r));

    private static void Move(SmallTown town, Entity person, int c, int r)
    {
        town.World.Set(person, SmallTown.At(c, r));
        town.Run(SightSystem.Round);
    }

    // The person is alone, so nobody else looks.
    private static (SmallTown Town, Entity Person) Explorer(Vision vision, int c = 10, int r = 55)
    {
        var town = new SmallTown(110);
        var person = town.Puppet(c, r);
        Sights.Begin(town.World, vision);
        return (town, person);
    }

    [Fact]
    public void A_place_is_unknown_then_seen_and_then_remembered_with_the_time_of_the_last_look()
    {
        var (town, person) = Explorer(Explore);
        Assert.Equal((View.Seen, View.Unknown), (At(town, 12, 55), At(town, 100, 55)));
        Assert.Null(Sights.LastLook(town.World, Ours, SmallTown.At(100, 55)));
        Move(town, person, 100, 55);
        var left = town.World.Now;
        town.Run(500);
        Assert.Equal((View.Remembered, View.Seen), (At(town, 12, 55), At(town, 100, 55)));
        Assert.InRange(Sights.LastLook(town.World, Ours, SmallTown.At(12, 55))!.Value, left - (2 * SightSystem.Round), left);
        Assert.Equal(town.World.Now, Sights.LastLook(town.World, Ours, SmallTown.At(100, 55)));
    }

    // Far away there is a place that nobody saw, and one that somebody left.
    [Theory]
    [InlineData(true, true, View.Remembered, View.Remembered)]
    [InlineData(true, false, View.Seen, View.Seen)]
    [InlineData(false, true, View.Unknown, View.Remembered)]
    [InlineData(false, false, View.Unknown, View.Seen)]
    public void The_two_choices_of_a_game_work_in_each_combination(bool isMapKnown, bool hasFog, View never, View before)
    {
        var (town, person) = Explorer(new(isMapKnown, hasFog));
        Move(town, person, 60, 10);
        Assert.Equal((never, before, View.Seen), (At(town, 100, 100), At(town, 5, 60), At(town, 60, 10)));
    }

    // Else the player cannot send the family there.
    [Fact]
    public void A_city_never_forgets_its_own_graves()
    {
        var (town, _) = Explorer(Explore);
        var (own, other) = (town.World.Create(), town.World.Create());
        foreach (var (grave, city) in ((Entity, int)[])[(own, Ours), (other, town.City(90, 55))])
        {
            town.World.Set(grave, new Grave(new(1, Sex.Male, 0), 0, 0, DeathCause.OldAge, 0, 0, Civilization.Rome, false, 1));
            town.World.Set(grave, SmallTown.At(100, 90));
            Ownership.Give(town.World, grave, city);
        }
        Assert.Equal((View.Seen, View.Unknown), (Sights.Of(town.World, Ours, own), Sights.Of(town.World, Ours, other)));
    }

    [Fact]
    public void Only_the_land_and_the_buildings_are_remembered()
    {
        var (town, person) = Explorer(Explore);
        var city = town.City(90, 55);
        var tree = town.Tree(14, 50);
        var hut = town.Building(BuildingType.Hut, 14, 58).For(town, city);
        var stranger = town.Person(16, 55).For(town, city);
        town.World.Set(stranger, new Controlled());
        var pile = town.World.Create();
        town.World.Set(pile, SmallTown.At(12, 52));
        town.World.Set(pile, new Pile(Good.Wood, 3, 0));
        pile.For(town, city);
        View[] All() => [.. new[] { tree, hut, stranger, pile }.Select(thing => Sights.Of(town.World, Ours, thing))];
        town.Run(SightSystem.Round);
        Assert.Equal([View.Seen, View.Seen, View.Seen, View.Seen], All());
        // The hut and the stranger look too, but not for us.
        Move(town, person, 100, 55);
        Assert.Equal([View.Remembered, View.Remembered, View.Unknown, View.Unknown], All());
        Assert.Equal(View.Seen, Sights.Of(town.World, Ours, person));
        town.World.Remove<Owner>(pile);
        Assert.Equal(View.Seen, Sights.Of(town.World, Ours, pile));
    }

    [Fact]
    public void A_known_map_has_the_land_but_not_the_buildings_of_others()
    {
        var town = new SmallTown(110);
        var city = town.City(90, 55);
        var hut = town.Building(BuildingType.Hut, 90, 55).For(town, city);
        town.Puppet(10, 55);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        Assert.Equal((View.Remembered, View.Unknown), (At(town, 91, 56), Sights.Of(town.World, Ours, hut)));
        Assert.False(Sights.Knows(town.World, Ours, city));
        Assert.Equal(View.Seen, Sights.Of(town.World, city, hut));
    }

    [Fact]
    public void The_memory_is_the_world_of_the_last_moment_and_not_of_the_look_before_it()
    {
        var (town, person) = Explorer(Explore);
        var city = town.City(90, 55);
        var gone = town.Building(BuildingType.Hut, 14, 50).For(town, city);
        var site = town.Site(BuildingType.Hut, 14, 58).For(town, city);
        town.Run(SightSystem.Round);
        town.World.Destroy(gone);
        town.World.Remove<Site>(site);
        Move(town, person, 100, 55);
        var known = Assert.Single(Sights.Remembered(town.World, Ours));
        Assert.Equal((site.Id, true), (known.Id, known.IsReady));
    }

    [Fact]
    public void A_building_that_goes_away_while_nobody_looks_stays_in_the_memory_until_somebody_looks_again()
    {
        var (town, person) = Explorer(Explore);
        var city = town.City(90, 55);
        var hut = town.Building(BuildingType.Hut, 14, 58).For(town, city);
        town.Run(SightSystem.Round);
        Move(town, person, 100, 55);
        town.World.Destroy(hut);
        var mill = town.Building(BuildingType.Mill, 14, 50).For(town, city);
        town.Run(100);
        var known = Assert.Single(Sights.Remembered(town.World, Ours));
        Assert.Equal((hut.Id, city, BuildingType.Hut, true), (known.Id, known.City, known.Building.Type, known.IsReady));
        Assert.Equal((View.Remembered, View.Unknown), (Sights.Of(town.World, Ours, hut), Sights.Of(town.World, Ours, mill)));
        Move(town, person, 12, 55);
        Assert.Equal((View.Unknown, View.Seen), (Sights.Of(town.World, Ours, hut), Sights.Of(town.World, Ours, mill)));
        Assert.Equal(mill.Id, Assert.Single(Sights.Remembered(town.World, Ours)).Id);
    }

    [Fact]
    public void At_night_and_in_a_forest_people_see_less_and_on_a_hill_they_see_more()
    {
        int Sees(Action<SmallTown>? prepare = null, Func<int, int, int>? height = null)
        {
            var town = new SmallTown(110, height: height);
            town.Puppet(50, 50);
            prepare?.Invoke(town);
            Sights.Begin(town.World, Explore);
            return Enumerable.Range(50, 60).Count(c => At(town, c, 50) == View.Seen);
        }
        var usual = Sees();
        var forest = Sees(town =>
        {
            for (var i = 0; i < 100; i++)
            {
                town.Tree(45 + (i % 10), 45 + (i / 10));
            }
        });
        var hill = Sees(height: (c, r) => 5_000 + (400 * Math.Max(0, 30 - Math.Max(Math.Abs(c - 50), Math.Abs(r - 50)))));
        Assert.InRange(Sees(town => town.WaitUntil(Clock.NightStart)), usual / 3, usual * 2 / 3);
        Assert.InRange(forest, 1, usual / 2);
        Assert.True(hill > usual, $"{hill} and {usual}");
    }

    [Fact]
    public void A_ready_building_looks_around_and_a_site_does_not()
    {
        var town = new SmallTown(110);
        town.Building(BuildingType.Hut, 20, 20);
        town.Site(BuildingType.Hut, 90, 90);
        town.Building(BuildingType.Road, 20, 90);
        Sights.Begin(town.World, Explore);
        Assert.Equal((View.Seen, View.Unknown, View.Unknown), (At(town, 25, 25), At(town, 90, 90), At(town, 20, 90)));
    }

    // Nobody forgets here, so all of the explored land is as it is now.
    [Fact]
    public void Without_fog_a_city_knows_what_changes_later_on_explored_land()
    {
        var (town, person) = Explorer(new(IsMapKnown: false, HasFog: false));
        var city = town.City(90, 55);
        var hut = town.Building(BuildingType.Hut, 14, 58).For(town, city);
        town.Run(SightSystem.Round);
        Move(town, person, 100, 55);
        town.World.Destroy(hut);
        town.Run(SightSystem.Round);
        Assert.False(Sights.Knows(town.World, Ours, city));
        Assert.Empty(Sights.Remembered(town.World, Ours));
        var store = town.Building(BuildingType.Store, 14, 50).For(town, city);
        Assert.Equal(View.Seen, Sights.Of(town.World, Ours, store));
        Assert.True(Sights.Knows(town.World, Ours, city));
    }

    [Fact, Trait("Time", "Long")]
    public void Absolute_vision_changes_nothing_in_the_state_of_a_game()
    {
        var without = GameRules.Systems().Where(system => system is not SightSystem).ToArray();
        Assert.Equal(GameRules.Systems().Count - 1, without.Length);
        var (plain, chosen) = (NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Rome] }, without), NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Rome], Vision = Vision.Absolute }, GameRules.Systems()));
        for (var i = 0; i < 200; i++)
        {
            plain.Tick();
            chosen.Tick();
        }
        Assert.Equal(plain.StateHash(), chosen.StateHash());
        Assert.Empty(chosen.All<SightMap>());
        Assert.All(chosen.All<Building>(), item => Assert.Equal(View.Seen, Sights.Of(chosen, Ours, item.Entity)));
    }

    [Fact]
    public void A_new_game_with_fog_sees_its_own_village_before_the_first_tick()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Rome], Vision = Explore }, GameRules.Systems());
        var city = world.All<City>().Single();
        Assert.Equal(View.Seen, Sights.Of(world, Ours, Ownership.Middle(world, Ours)));
        Assert.Equal(View.Unknown, Sights.Of(world, Ours, city.Component.Middle));
        Assert.Equal(View.Seen, Sights.Of(world, city.Entity.Id, city.Component.Middle));
    }
}
