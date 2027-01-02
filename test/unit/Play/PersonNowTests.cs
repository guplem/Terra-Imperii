using System.Text.RegularExpressions;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// What a person does, why, where they go and what comes then. A false reason is worse than none.
public sealed partial class PersonNowTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");

    private readonly SmallTown _town = new();

    private World World => _town.World;

    private PersonNow Now(Entity person) => PersonNow.Of(World, English, person.Id);

    private Entity Does(Entity person, Errand errand, Act act)
    {
        World.Set(person, errand);
        World.Set(person, new Doing(act, World.Now, 0));
        return person;
    }

    [Fact]
    public void A_newcomer_says_that_the_family_moves_here()
    {
        var hut = _town.Building(BuildingType.Hut, 30, 30);
        var me = _town.Settler(5, 5);
        World.Set(me, new Resident(hut.Id));
        World.Set(me, new Newcomer(0));
        World.Set(me, new Doing(Act.WalkTo(hut), 0, 0));
        var now = Now(me);
        Assert.Equal(("Moves here to live with you", "Heard of a free home and enough food"), (now.Doing, now.Why));
        Assert.Equal((hut.Id, "Home", "Moves here to live with you"), (now.Goal, now.Link, now.Brief));
        Assert.Equal("Se muda aquí para vivir contigo", PersonWords.Doing(World, Spanish, me.Id));

        // A meal on the way is a meal, and the new home comes after it.
        var store = _town.Building(BuildingType.Store, 10, 10, 0, (Good.Bread, 9));
        now = Now(Does(me, new(ErrandKind.Eat, 0, store.Id, Good.Bread, 1), Act.WalkTo(store)));
        Assert.Equal(("Goes to eat", "goes on to the new home"), (now.Doing, now.Then));

        World.Remove<Errand>(me);
        World.Remove<Newcomer>(me);
        World.Set(me, new Doing(Act.WalkTo(hut), 0, 0));
        Assert.Equal("Walks", Now(me).Doing);
    }

    [Fact]
    public void A_carrier_says_what_the_site_lacks_and_what_comes_then()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 40));
        var site = _town.Site(BuildingType.Well, 10, 10);
        var needs = BuildingKinds.Of(BuildingType.Well, Civilization.Rome).Cost[Good.Stone];
        var me = Does(_town.Person(30, 40), new(ErrandKind.Haul, site.Id, store.Id, Good.Stone, 2), Act.WalkTo(store));
        var now = Now(me);
        Assert.Equal(("Goes to fetch stone", $"The building site still needs {needs} stones", "brings it to the building site"), (now.Doing, now.Why, now.Then));
        Assert.Equal((store.Id, "Store"), (now.Goal, now.Place));
        Assert.InRange(now.Metres, 1, 30);

        World.Set(me, new Hands(Good.Stone, 2, Good.None));
        Does(me, new(ErrandKind.Haul, site.Id, 0, Good.Stone, 2), Act.WalkTo(site));
        now = Now(me);
        Assert.Equal(("Brings 2 stones to the building site", "", site.Id, "Site: Well"), (now.Doing, now.Then, now.Goal, now.Place));

        // The tile beside the line leads to the site, so the panel does not say it again.
        Assert.Equal("Brings 2 stones", now.Brief);
        now = Now(Does(me, new(ErrandKind.Build, site.Id), Act.WalkTo(site)));
        Assert.Equal(("Goes to build", site.Id, "Well"), (now.Brief, now.Goal, now.Link));
    }

    [Fact]
    public void Bread_goes_home_because_the_pantry_is_empty()
    {
        var (home, other) = (_town.Building(BuildingType.Hut, 10, 10), _town.Building(BuildingType.Hut, 30, 10));
        var (me, neighbor) = (_town.Settler(20, 20), _town.Settler(40, 20));
        foreach (var (person, place) in ((Entity, Entity)[])[(me, home), (neighbor, other)])
        {
            World.Set(person, new Resident(place.Id));
            World.Set(place, new Household(1, false, 10, false, false));
        }
        World.Set(me, new Hands(Good.Bread, 6, Good.None));
        Does(me, new(ErrandKind.Haul, home.Id, 0, Good.Bread, 6), Act.WalkTo(home));
        Assert.Equal(("Brings 6 loaves home", "The pantry is empty"), (Now(me).Doing, Now(me).Why));
        Assert.Equal("Lleva 6 panes a casa", PersonNow.Of(World, Spanish, me.Id).Doing);

        Does(me, new(ErrandKind.Haul, other.Id, 0, Good.Bread, 6), Act.WalkTo(other));
        Assert.Equal($"Brings 6 loaves to the home of {PersonWords.Name(World, English, neighbor.Id)}", Now(me).Doing);
    }

    [Fact]
    public void An_order_of_the_player_is_the_reason_until_it_ends()
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        var pile = Piles.Drop(World, SmallTown.At(26, 24), Good.Wood, 1);
        var me = _town.Person(20, 20);
        _town.Order(new Send(me.Id, new(ErrandKind.Haul, store.Id, pile.Id, Good.Wood, 1)));
        _town.Run(2);
        Assert.Equal("You gave this order", Now(me).Why);
        _town.Until(() => !World.Has<Errand>(me), 20_000);
        _town.Run(1);
        Assert.NotEqual("You gave this order", Now(me).Why);
        Assert.False(World.Has<Sent>(me));
    }

    // The next load goes to the same store, but nobody ordered it.
    [Fact]
    public void The_second_load_is_no_order()
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        var piles = Enumerable.Range(0, 2).Select(i =>
        {
            var pile = World.Create();
            World.Set(pile, SmallTown.At(38 + (2 * i), 40));
            World.Set(pile, new Pile(Good.Stone, 1, World.Now));
            return pile;
        }).ToArray();
        var me = _town.Person(40, 42);
        World.Set(me, new Job(store.Id, true));
        _town.Order(new Send(me.Id, new(ErrandKind.Haul, store.Id, piles[1].Id, Good.Stone, 1)));
        _town.Run(2);
        Assert.Equal("You gave this order", Now(me).Why);
        _town.Until(() => _town.Stored(store, Good.Stone) == 1, 2_000);
        _town.Until(() => World.TryGet<Errand>(me, out var errand) && errand.From == piles[0].Id, 100);
        Assert.Equal("The goal of the store is 80 stones. It has 1", Now(me).Why);
    }

    [Fact]
    public void A_walk_to_a_full_site_is_an_order()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        var me = _town.Settler(10, 10);
        _town.Order(new Perform(me.Id, Act.WalkTo(site)));
        _town.Run(2);
        Assert.Equal("You gave this order", Now(me).Why);
    }

    [Fact]
    public void A_farmer_with_ripe_grain_and_a_full_barn_says_so()
    {
        var farm = _town.Farm(30, 30, 8);
        var field = World.Get<Field>(farm)!;
        for (var i = 0; i < field.Cells.Count; i++)
        {
            World.Set(field.Plot(i), World.Get<Plot>(field.Plot(i))!.Sow(0));
        }
        _town.WaitUntil(Settlers.Day * 5 / 2);
        var me = _town.Settler(20, 20);
        World.Set(me, new Job(farm.Id, false));
        World.Set(me, new Doing(Act.Wait(20), World.Now, World.Now + 20));
        Assert.Equal("", Now(me).Why);
        var limit = Storage.Limit(World, farm, Good.Grain);
        World.Set(farm, new Stock(Amounts.Of((Good.Grain, limit))));
        Assert.Equal($"The shelf is full: {limit} of {limit} sacks of grain", Now(me).Why);
    }

    [Fact]
    public void Somebody_with_no_order_builds_what_the_player_planned()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        var me = Does(_town.Person(20, 20), new(ErrandKind.Build, site.Id), Act.WalkTo(site));
        Assert.Equal("You want it here. 0 % is ready", Now(me).Why);
    }

    [Fact]
    public void Who_waits_says_what_is_full_or_what_is_missing()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        var me = _town.Settler(20, 20);
        World.Set(me, new Job(mill.Id, false));
        World.Set(me, new Doing(Act.Wait(20), 0, 20));
        Assert.Equal("There is no grain to work with", Now(me).Why);

        var limit = Storage.Limit(World, mill, Good.Flour);
        World.Set(mill, new Stock(Amounts.Of((Good.Flour, limit), (Good.Grain, 4))));
        Assert.Equal($"The shelf is full: {limit} of {limit} sacks of flour", Now(me).Why);
    }

    [Fact]
    public void A_free_person_says_which_site_waits_for_goods()
    {
        _town.Site(BuildingType.Well, 30, 30);
        var me = _town.Settler(20, 20);
        World.Set(me, new Doing(Act.Wait(20), 0, 20));
        Assert.StartsWith("No goods for the building site yet: it needs ", Now(me).Why, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ErrandKind.Eat, 300, "Is hungry")]
    [InlineData(ErrandKind.Drink, 300, "Is thirsty")]
    [InlineData(ErrandKind.Drink, 600, "The way is long, so it is better now")]
    [InlineData(ErrandKind.Sleep, 50, "Slept too little")]
    public void The_body_gives_its_reason(ErrandKind kind, int value, string why)
    {
        var me = _town.Settler(20, 20, needs: new(value, value, value, Needs.Full, Needs.Full, Good.Bread));
        Assert.Equal(why, Now(Does(me, new(kind, 0), new Act(Deed.Walk, Place: SmallTown.At(30, 30)))).Why);
    }

    [Fact]
    public void Whoever_brings_a_tool_back_does_not_fetch_it()
    {
        var quarry = _town.Building(BuildingType.Quarry, 30, 30);
        var site = _town.Site(BuildingType.Hut, 10, 10);
        var me = _town.Person(20, 20);
        World.Set(me, new Hands(Good.None, 0, Good.StonePick, quarry.Id));
        Assert.Equal("Brings the tool back", Now(Does(me, new(ErrandKind.Build, site.Id), Act.WalkTo(quarry))).Doing);
        World.Set(me, new Job(quarry.Id, false));
        World.Set(me, Hands.Empty);
        var now = Now(Does(me, new(ErrandKind.Craft, quarry.Id), Act.Take(quarry, Good.StonePick, 1)));
        Assert.Equal(("Goes to fetch the tool", "digs stone"), (now.Doing, now.Then));
    }

    // A child who plays, an evening walk and a visit on an order.
    [Fact]
    public void Free_time_has_its_reason_too()
    {
        var market = _town.Building(BuildingType.Market, 30, 30);
        var (child, guest) = (_town.Settler(20, 20, 5), _town.Settler(20, 22));
        World.Set(child, new Doing(Act.Wait(20), 0, 20));
        Assert.Equal("Children play, and sometimes they bring something home", Now(child).Why);
        _town.Order(new GoOut(guest.Id, market.Id));
        _town.Run(2);
        Assert.Equal("You gave this order", Now(guest).Why);
        Assert.Equal((market.Id, "Market"), (Now(guest).Goal, Now(guest).Place));
        World.Set(guest, new Visit(Deed.Browse, market.Id, 0, 1));
        Assert.Equal("No work waits now", Now(guest).Why);
    }

    [Fact]
    public void A_stranger_keeps_the_reason()
    {
        var home = _town.Building(BuildingType.Hut, 30, 30).For(_town, _town.City(50, 50));
        var stranger = Does(_town.Person(20, 20).For(_town, World.Get<Owner>(home)!.City), new(ErrandKind.Build, home.Id), Act.WalkTo(home));
        Assert.Equal(("", "", 0), (Now(stranger).Why, Now(stranger).Then, Now(stranger).Goal));
    }

    // A new errand or a new workshop needs its reason in both languages.
    [Fact]
    public void Each_kind_of_errand_and_each_workshop_has_a_reason()
    {
        var home = _town.Building(BuildingType.Hut, 40, 40);
        var me = _town.Settler(20, 20, needs: new(100, 100, 50, 100, Needs.Full, Good.Bread));
        World.Set(me, new Resident(home.Id));
        World.Set(home, new Household(1, false, 10, false, false));
        foreach (var texts in (Texts[])[English, Spanish])
        {
            foreach (var kind in Enum.GetValues<ErrandKind>())
            {
                // Each of these needs a place of its own, and the other tests have them.
                if (kind is ErrandKind.Craft or ErrandKind.Gather or ErrandKind.Mourn or ErrandKind.Haul)
                {
                    continue;
                }
                Does(me, new(kind, home.Id, 0, kind == ErrandKind.MakeTool ? Good.StoneAxe : Good.None), Act.WalkTo(home));
                IsSentence(PersonNow.Of(World, texts, me.Id).Why, $"{kind}");
            }
            foreach (var civilization in Enum.GetValues<Civilization>())
            {
                foreach (var type in Enum.GetValues<BuildingType>().Where(type => BuildingKinds.Of(type, civilization) is { Recipes.Count: > 0, Jobs: > 0, Digs: Good.None }))
                {
                    Assert.NotEqual($"why.Craft.{type}", texts[$"why.Craft.{type}"]);
                }
            }
        }
    }

    // One day of spring and one of winter, in a town with work for everybody.
    [Theory, Trait("Time", "Long")]
    [InlineData(0)]
    [InlineData(3)]
    public void Nobody_has_an_empty_reason_on_any_day(int season)
    {
        var town = new SmallTown(ground: (_, r) => r > 50 ? Ground.Stone : Ground.Grass);
        town.WaitUntil(season * Settlers.Day);
        town.Building(BuildingType.Store, 28, 28, 0, (Good.Wood, 60), (Good.Stone, 40), (Good.StoneAxe, 12), (Good.StonePick, 12), (Good.StoneFieldTools, 12), (Good.Flour, 3), (Good.Bread, 90));
        town.Farm(12, 34, 16);
        town.Building(BuildingType.Quarry, 30, 54);
        town.Building(BuildingType.WoodCamp, 40, 34);
        town.Building(BuildingType.Mill, 10, 20);
        town.Building(BuildingType.Bakery, 20, 14);
        town.Building(BuildingType.Well, 30, 20);
        foreach (var (c, r) in ((int, int)[])[(20, 24), (40, 20), (48, 24), (48, 14)])
        {
            town.Building(BuildingType.Hut, c, r);
        }
        for (var i = 0; i < 30; i++)
        {
            town.Tree(47 + (i % 6), 36 + (i / 6));
        }
        for (var i = 0; i < 4; i++)
        {
            var parents = town.Couple(26 + (2 * i), 40);
            town.Child(26 + (2 * i), 42, 6 + i, parents);
        }
        town.Order(new PlaceBuilding(BuildingType.Hut, 34, 8, 0));
        var languages = new[] { English, Spanish };
        HashSet<string> seen = [];
        for (var i = 0; i < Settlers.Day / 20; i++)
        {
            town.Run(20);
            foreach (var (person, _) in town.World.All<Citizen>())
            {
                if (!town.World.Has<Doing>(person))
                {
                    // Between two actions, for one tick. The panel keeps the last words then.
                    continue;
                }
                foreach (var texts in languages)
                {
                    var now = PersonNow.Of(town.World, texts, person.Id);
                    if (now.Why.Length == 0 && town.World.Has<Job>(person) && !town.World.Has<Errand>(person))
                    {
                        // The own place could go on, but its worker does not, such as before a meal. The panel guesses no reason then.
                        continue;
                    }
                    IsSentence(now.Why, $"{now.Doing} | {(town.World.TryGet<Errand>(person, out var errand) ? errand : null)} | {(town.World.TryGet<Doing>(person, out var doing) ? doing : null)}");
                    Assert.DoesNotMatch(Key(), now.Then);
                    Assert.DoesNotMatch(Key(), now.Place);
                    seen.Add(now.Why);
                }
            }
        }
        Assert.True(seen.Count > 16, string.Join('\n', seen));
    }

    private static void IsSentence(string why, string about)
    {
        Assert.False(string.IsNullOrEmpty(why), $"No reason: {about}");
        Assert.DoesNotMatch(Key(), why);
    }

    [GeneratedRegex(@"[a-z]\.[A-Z]|\{|why\.")]
    private static partial Regex Key();
}
