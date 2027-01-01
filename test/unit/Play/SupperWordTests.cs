using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Panels;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The player can follow the supper of a family: in the lines of its people, in the panel of the home and at its fire.</summary>
public sealed class SupperWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();
    private readonly Entity _home;
    private readonly Entity _well;
    private readonly Entity[] _family;

    public SupperWordTests()
    {
        _well = _town.Building(BuildingType.Well, 30, 31);
        _home = _town.Building(BuildingType.Hut, 22, 38, 2);
        _town.WaitUntil(Clock.NightStart - 1_200);
        var couple = _town.Couple(28, 35);
        _family = [couple.Woman, couple.Man];
        _town.Run(101);
        foreach (var person in _family)
        {
            _town.World.Set(person, Needs.Fresh with { Food = 480 });
        }
        _town.World.Set(_home, new Stock(Amounts.Of((Good.Bread, 12), (Good.Berries, 3))));
    }

    private World World => _town.World;

    private string[] Counts() => [.. GoodCounts.Home(World, English, _home).Select(count => $"{count.Name} {count.Number}")];

    [Fact]
    public void The_player_reads_each_step_of_the_supper_and_sees_the_fire()
    {
        var keeper = World.Get<Keeper>(_home).Person;
        HashSet<string> cook = [], others = [], brief = [];
        for (var i = 0; i < 2_500; i++)
        {
            _town.Run(1);
            foreach (var person in _family)
            {
                (person.Id == keeper ? cook : others).Add(PersonWords.Doing(World, English, person.Id));
            }
            brief.Add(BuildingNow.Of(World, English, _home.Id).Words);
            var isLit = HomeFires.Lit(World).Contains(_home.Id);
            Assert.True(isLit || !Supper.IsHot(World, _home));
            if (World.TryGet<Errand>(new(keeper), out var errand) && errand.Kind == Sim.Work.ErrandKind.Cook)
            {
                Assert.Equal("A warm supper for the home", PersonWhy.Of(World, English, keeper));
            }
        }
        Assert.Superset(new HashSet<string> { "Goes for a jar of water for the supper", "Fills a jar with water", "Brings water for the supper", "Cooks a warm meal", "Eats a warm meal together with the others" }, cook);
        Assert.Contains("Waits at the fire for the supper", others);
        Assert.Contains("Eats a warm meal together with the others", others);
        Assert.Superset(new HashSet<string> { "", "Supper is on the fire", "A warm supper is ready" }, brief);
        Assert.Equal("Ate a warm meal at home", English["mood.WarmMeal"]);
    }

    [Fact]
    public void The_panel_of_the_home_shows_the_jar_and_the_pot_only_when_they_are_there()
    {
        Assert.DoesNotContain(Counts(), count => count.StartsWith("Stew", StringComparison.Ordinal) || count.StartsWith("Water", StringComparison.Ordinal));
        World.Set(_home, new Stock(Amounts.Of((Good.Bread, 4), (Good.Water, 1), (Good.Stew, 7))));
        Assert.Equal(["Stew 7", "Water 1"], Counts().Take(2));
        Assert.Equal(English["home.stew.cold"], GoodCounts.Home(World, English, _home)[0].More);
        World.Set(_home, new Supper(World.Now, Amounts.Of((Good.Bread, 4)), 3));
        Assert.Equal(English["home.stew.hot"], GoodCounts.Home(World, English, _home)[0].More);
    }

    [Fact]
    public void A_home_that_cannot_cook_says_why_and_what_helps()
    {
        World.Set(_home, World.Get<Household>(_home) with { WaterMetres = 180 });
        Assert.Equal("No supper: no water near", BuildingNow.Of(World, English, _home.Id).Words);
        Assert.Contains("Build a well", BuildingNow.Rest(World, English, _home.Id), StringComparison.Ordinal);
        World.Set(_home, World.Get<Household>(_home) with { WaterMetres = 30 });
        Assert.Equal("", BuildingNow.Of(World, English, _home.Id).Words);
        _town.WaitUntil(Clock.NightStart - 600);
        World.Set(_home, new Stock(Amounts.Of((Good.Bread, 1))));
        Assert.Equal("No supper: too little food", BuildingNow.Of(World, English, _home.Id).Words);
        Assert.Contains("each person", BuildingNow.Rest(World, English, _home.Id), StringComparison.Ordinal);
    }

    [Fact]
    public void The_player_cooks_by_hand()
    {
        var me = _family[0];
        World.Set(me, new Controlled());
        World.Remove<Doing>(me);
        World.Remove<Errand>(me);
        World.Set(me, Needs.Fresh with { Food = 480 });
        World.Set(me, World.Get<Building>(_well).Entrance.Center);
        Do(me, "Fill a jar for the supper");
        Assert.Equal(Good.Water, World.Get<Hands>(me).Load);
        World.Set(me, World.Get<Building>(_home).Entrance.Center);
        _town.Order(new Perform(me.Id, Act.Put(_home, Good.Water, 1)));
        _town.Run(40);
        Assert.Equal(1, _town.Stored(_home, Good.Water));
        Do(me, "Go in: Sleep");
        Do(me, "Cook a warm meal");
        Assert.True(Supper.IsHot(World, _home));
    }

    private void Do(Entity me, string words)
    {
        var hand = new Handwork(World, English, me.Id).Look(World.Get<Position>(me), new Vector2(0, 1));
        var choice = hand.Choices.FirstOrDefault(choice => choice.Text == words);
        Assert.True(choice is not null, hand.Why + string.Join(" | ", hand.Choices.Select(item => item.Text)));
        _town.Order(new Perform(me.Id, choice.Act));
        _town.Run(1);
        Assert.Empty(World.All<RefusedOrder>());
        _town.Until(() => !World.Has<Doing>(me), 2_000);
    }
}
