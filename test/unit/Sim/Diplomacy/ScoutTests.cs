using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// People of a computer city walk by what they know, and never by what the fog hides.
public sealed class ScoutTests
{
    private const int Ours = Ownership.FirstCity;
    private const int Day = Calendar.TicksPerDay;

    // The west is stone in one of the two games. Nobody of the city ever saw it.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void On_a_map_to_explore_the_searchers_choose_no_place_by_hidden_land(bool isMapKnown, bool isSame)
    {
        Position[] Places(Ground west)
        {
            var town = new SmallTown(200, (c, _) => c < 110 ? west : Ground.Grass);
            var city = town.City(170, 100);
            town.Building(BuildingType.Store, 168, 98, 0, (Good.Bread, 60)).For(town, city);
            for (var i = 0; i < 6; i++)
            {
                town.Settler(168 + i, 104).For(town, city);
            }
            Sights.Begin(town.World, new(isMapKnown, true));
            Scouts.Send(town.World, new(), city, Ours);
            Scouts.Send(town.World, new(), city, Ours);
            return [.. town.World.All<Lookout>().Select(item => item.Component.Place)];
        }
        Assert.Equal(2, Places(Ground.Grass).Length);
        Assert.Equal(isSame, Places(Ground.Grass).SequenceEqual(Places(Ground.Stone)));
    }

    // Our first store and square are gone, and the new ones stand where nobody of them ever was.
    [Fact]
    public void A_messenger_goes_to_the_place_that_the_own_city_knows_and_finds_the_new_square_from_there()
    {
        var (town, city, store, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 60)]);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        town.World.Set(new Entity(city), new SightSystem().Story(town.World, Ours, city));
        town.World.Destroy(store);
        town.World.Destroy(Terra.Sim.Deals.Squares.Of(town.World, Ours).Single());
        town.Building(BuildingType.Store, 14, 98, 0, (Good.Bread, 60));
        town.Building(BuildingType.Square, 7, 98);
        Assert.True(Envoys.Send(town.World, city, new(Ours, Purpose.Greet, 0, Stage.Go, town.World.Now, Load.None, Load.None)));
        var old = SmallTown.At(16, 50);
        var nearest = int.MaxValue;
        town.Until(() =>
        {
            foreach (var (person, journey) in town.World.All<Journey>().Where(item => item.Component.Purpose == Purpose.Greet))
            {
                var at = town.World.Get<Position>(person);
                nearest = Math.Min(nearest, Math.Max(Math.Abs(at.X - old.X), Math.Abs(at.Z - old.Z)));
            }
            return town.Messenger(Purpose.Greet) != 0;
        }, Day);
        Assert.InRange(nearest, 0, 30_000);
        Assert.InRange(town.World.Get<Position>(new(town.Messenger(Purpose.Greet))).Z, 180_000, 220_000);
    }

    private static (SmallTown Town, int City, Entity Person) Searcher(Needs needs, Position goal, Func<int, int, Ground>? ground = null)
    {
        var town = new SmallTown(200, ground);
        var city = town.City(170, 100);
        town.Building(BuildingType.Store, 168, 98, 0, (Good.Bread, 60)).For(town, city);
        var person = town.Settler(100, 100).For(town, city);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        town.World.Set(person, needs);
        town.World.Set(person, new Journey(city, Purpose.Look, 0, Stage.Go, town.World.Now, Load.None, Load.None));
        town.World.Set(person, new Lookout(goal, Ours, true));
        return (town, city, person);
    }

    // The searcher stands at the place. The nearest next place and the way home are at least 70 cells.
    [Theory]
    [InlineData(1000, true)]
    [InlineData(190, false)]
    public void A_searcher_goes_on_only_with_food_for_the_next_place_and_the_way_home(int food, bool goesOn)
    {
        var (town, _, person) = Searcher(Needs.Fresh with { Food = food }, SmallTown.At(100, 100));
        Assert.Equal(goesOn, Scouts.Next(town.World, new(), person) != null);
    }

    [Theory]
    [InlineData(1000, true)]
    [InlineData(140, false)]
    public void A_hungry_searcher_turns_back_in_the_middle_of_the_way(int food, bool goesOn)
    {
        var (town, _, person) = Searcher(Needs.Fresh with { Food = food }, SmallTown.At(20, 100));
        town.World.Set(person, new Doing(Act.WalkTo(SmallTown.At(20, 100)), 0, Day));
        Scouts.LookUp(town.World, person);
        Assert.Equal(goesOn, town.World.Has<Doing>(person));
        Assert.Equal(goesOn, Scouts.Next(town.World, new(), person) != null);
    }

    [Fact]
    public void A_searcher_goes_home_when_another_one_was_home_with_the_news()
    {
        var (town, city, person) = Searcher(Needs.Fresh, SmallTown.At(20, 100));
        town.Building(BuildingType.Hut, 20, 20);
        Assert.NotNull(Scouts.Next(town.World, new(), person));
        town.World.Set(new Entity(city), new SightSystem().Story(town.World, Ours, city));
        Assert.Null(Scouts.Next(town.World, new(), person));
    }

    [Fact]
    public void A_searcher_drinks_at_a_river_near_the_way_and_no_view_stops_the_drink()
    {
        var (town, _, person) = Searcher(Needs.Fresh with { Water = 300 }, SmallTown.At(20, 100), (_, r) => r is 90 or 91 ? Ground.River : Ground.Grass);
        town.Until(() => town.World.Get<Needs>(person).Water > 900, 600);
        Assert.Equal(Stage.Go, town.World.Get<Journey>(person).Stage);
    }
}
