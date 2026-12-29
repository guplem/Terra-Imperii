using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// What the action key offers to a body under direct control.
public sealed class HandworkTests
{
    private static readonly Vector2 South = new(0, 1);
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();

    private Hand Look(Entity me, Vector2? front = null) =>
        new Handwork(_town.World, English, me.Id).Look(_town.World.Get<Position>(me)!, front ?? South);

    private void Press(Entity me, int most = 2_000)
    {
        var hand = Look(me);
        Assert.True(hand.IsSure, hand.Why);
        _town.Order(new Perform(me.Id, hand.Choices[0].Act));
        _town.Run(1);
        Assert.Empty(_town.World.All<RefusedOrder>());
        _town.Until(() => !_town.World.Has<Doing>(me), most);
    }

    private void Give(Entity me, Good load, int amount, Good tool = Good.None, int home = 0) =>
        _town.World.Set(me, new Hands(load, amount, tool, home));

    private void Go(Entity me, Cell cell) => _town.World.Set(me, cell.Center);

    [Fact]
    public void A_person_under_direct_control_can_practice_with_weapons()
    {
        _town.Building(BuildingType.TrainingGround, 20, 20);
        var me = _town.Puppet(22, 22);
        Assert.Equal("Practice with weapons", Look(me).Choices[0].Text);
        Press(me);
        Assert.True(_town.World.Get<Skills>(me).Practice(Skill.Fighting) > 0);
    }

    // The spear of the rack is the first step of the exercise, and with it the same key goes on.
    [Fact]
    public void In_a_clearing_one_key_takes_the_spear_and_then_practices()
    {
        var clearing = _town.Building(BuildingType.TrainingClearing, 20, 20, 0, (Good.HardenedSpear, 2));
        var me = _town.Puppet(22, 22);
        Go(me, _town.World.Get<Building>(clearing).Entrance);
        Assert.Equal("Take 1 fire-hardened spear to practice", Look(me).Choices[0].Text);
        Assert.Single(Look(me).Choices, choice => choice.Act.Deed == Deed.Take);
        Press(me);
        Assert.Equal("Go in: Practice with weapons", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal("Practice with weapons", Look(me).Choices[0].Text);
        Assert.Contains(Look(me).Choices, choice => choice.Act.Deed == Deed.Put && choice.Act.Good == Good.HardenedSpear);
        Press(me);
        Assert.True(_town.World.Get<Skills>(me).Practice(Skill.Fighting) > 0);
        Assert.Equal(Good.HardenedSpear, _town.World.Get<Hands>(me).Weapon);
    }

    [Theory]
    [InlineData(2, 0, "All the spears are in use")]
    [InlineData(0, 0, "No spear is left here")]
    [InlineData(2, 2, "All the places to practice are taken")]
    public void Who_cannot_practice_in_a_clearing_reads_why(int others, int onTheRack, string why)
    {
        var clearing = _town.Building(BuildingType.TrainingClearing, 20, 20, 0, (Good.HardenedSpear, onTheRack));
        for (var i = 0; i < others; i++)
        {
            var other = _town.Puppet(21 + i, 21);
            Give(other, Good.HardenedSpear, 1);
            _town.World.Set(other, new Doing(Act.Work(Deed.Train, clearing), 0, 10_000));
            _town.World.Set(other, new Job(clearing.Id, true, true));
        }
        var me = _town.Puppet(22, 22);
        Assert.Equal(why, Look(me).Why);
        Assert.Equal(others == 0 ? "Nobody works here yet" : onTheRack == 0 ? why : "People practice with spears", BuildingWords.State(_town.World, English, clearing.Id));
        // The rack is empty, and the panel says it below the name.
        Assert.Equal(others == 0 ? "Nobody works here" : onTheRack == 0 ? "All spears are in use" : "", BuildingNow.Of(_town.World, English, clearing.Id).Words);
    }

    [Fact]
    public void A_person_under_direct_control_takes_the_arms_and_puts_them_back()
    {
        var ground = _town.Building(BuildingType.TrainingGround, 20, 20, 0, (Good.Sword, 1), (Good.Shield, 1));
        var me = _town.Puppet(22, 22);
        void Pick(Deed deed, Good good)
        {
            var hand = Look(me);
            var act = Assert.Single(hand.Choices, choice => choice.Act.Target == ground.Id && choice.Act.Deed == deed && choice.Act.Good == good).Act;
            _town.Do(me, act);
        }
        Pick(Deed.Take, Good.Sword);
        Pick(Deed.Take, Good.Shield);
        Assert.Equal("1 sword and 1 shield", PersonWords.Hands(_town.World, English, me.Id), ignoreCase: true);
        Assert.Contains(Look(me).Choices, choice => choice.Act == Act.Drop(Good.Shield, 1));
        Pick(Deed.Put, Good.Shield);
        Pick(Deed.Put, Good.Sword);
        Assert.Equal((1, 1), (_town.Stored(ground, Good.Sword), _town.Stored(ground, Good.Shield)));
        _town.World.Set(me, new Duty(DutyKind.Defend, 0, new([new Cell(20, 20)]), 0, 0, 0));
        Assert.Equal("Soldier", PersonWords.Job(_town.World, English, me.Id));
    }

    [Fact]
    public void One_key_chops_takes_carries_and_stores()
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        var tree = _town.Tree(20, 20);
        var me = _town.Puppet(20, 20);
        Assert.Equal("Chop the tree (slow without an axe)", Look(me).Choices[0].Text);
        Press(me);
        Assert.False(_town.World.Has<Tree>(tree));
        Assert.Equal("The tree falls", Look(me).Why);
        _town.Run(Falling.Ticks);
        Go(me, Cell.Of(_town.World.Get<Position>(_town.World.All<Pile>().Single().Entity)));
        Assert.Equal("Take 2 logs", Look(me).Choices[0].Text);
        Press(me);
        Go(me, _town.World.Get<Building>(store)!.Entrance);
        Assert.Equal("Put 2 logs in the store", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal(2, _town.Stored(store, Good.Wood));
    }

    [Theory]
    [InlineData(BuildingType.Store, "Go to the door")]
    [InlineData(BuildingType.Well, "Come a little closer")]
    [InlineData(BuildingType.Temple, "")]
    public void Beside_a_useful_building_the_words_lead_to_its_door(BuildingType type, string words)
    {
        var building = _town.World.Get<Building>(_town.Building(type, 30, 30))!;
        var west = building.Cells().OrderBy(cell => cell.C).ThenBy(cell => cell.R).First();
        var me = _town.Puppet(west.C - 1, west.R);
        Assert.Equal(words, Look(me).Why);
        Go(me, new(west.C - 4, west.R));
        Assert.Equal("", Look(me).Why);
    }

    [Fact]
    public void Inside_the_own_home_nobody_asks_for_the_door()
    {
        var home = _town.Building(BuildingType.Hut, 30, 30);
        _town.Building(BuildingType.Store, 36, 30);
        var building = _town.World.Get<Building>(home);
        var me = _town.Puppet(10, 10);
        _town.World.Set(me, new Resident(home.Id));
        Assert.All(building.Cells(), cell =>
        {
            Go(me, cell);
            Assert.DoesNotContain("door", Look(me).Why, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void A_well_is_no_house_so_nobody_goes_in()
    {
        var well = _town.Building(BuildingType.Well, 30, 30);
        var me = _town.Puppet(10, 10);
        Go(me, _town.World.Get<Building>(well)!.Entrance);
        Assert.Equal(("Step up to the well", Deed.Enter), (Look(me).Choices[0].Text, Look(me).Choices[0].Act.Deed));
        Press(me);
        Assert.Equal("Draw water", Look(me).Choices[0].Text);
    }

    [Fact]
    public void The_thing_in_front_wins()
    {
        var north = _town.World.Create();
        _town.World.Set(north, new Position(41_000, 40_000));
        _town.World.Set(north, new Tree(TreeKind.Broadleaf, 1000, 0));
        var south = Piles.Drop(_town.World, new(41_000, 42_000), Good.Grain, 2);
        var me = _town.Puppet(20, 20);
        Assert.Equal(south.Id, Look(me, South).Choices[0].Act.Target);
        Assert.Equal(north.Id, Look(me, -South).Choices[0].Act.Target);
    }

    [Fact]
    public void A_thing_a_little_too_far_asks_to_come_closer()
    {
        _town.Tree(20, 21);
        var me = _town.Puppet(20, 20);
        Assert.Equal("Come a little closer", Look(me).Why);
        Assert.Empty(Look(me).Choices);
        Assert.Equal("", Look(me, -South).Why);
    }

    [Fact]
    public void A_shield_leaves_no_hand_for_a_log_so_the_key_lays_it_down()
    {
        Piles.Drop(_town.World, SmallTown.At(20, 20), Good.Wood, 2);
        var me = _town.Puppet(20, 20);
        Give(me, Good.None, 0, Good.Shield);
        var hand = Look(me);
        Assert.StartsWith("The hands are full", hand.Why, StringComparison.Ordinal);
        Assert.Equal("Put 1 shield on the ground", hand.Choices[0].Text);
        Assert.True(hand.IsSure);

        Press(me);
        Assert.StartsWith("Take 2 logs", Look(me).Choices[0].Text, StringComparison.Ordinal);
        Give(me, Good.None, 0, Good.Shield);

        // On empty ground, nobody wants to lose the shield with the wrong key.
        Go(me, new(10, 10));
        Assert.False(Look(me).IsSure);
        Assert.Single(Look(me).Choices);
    }

    [Fact]
    public void At_a_workplace_the_key_takes_the_tool_goes_in_works_and_takes_the_goods()
    {
        var quarry = _town.Building(BuildingType.Quarry, 20, 20, 0, (Good.StonePick, 1));
        var building = _town.World.Get<Building>(quarry)!;
        var me = _town.Puppet(10, 10);
        Go(me, building.Entrance);
        Assert.Equal("Take a stone pick", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal("Go in: Break stone (2.5 times as fast with a stone pick)", Look(me).Choices[0].Text);
        Press(me);
        Assert.True(building.Covers(Cell.Of(_town.World.Get<Position>(me)!)));
        Assert.Equal("Break stone (2.5 times as fast with a stone pick)", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal(1, _town.Stored(quarry, Good.Stone));
        Assert.Contains(Look(me).Choices, choice => choice.Text == "Put a stone pick back");
    }

    [Theory]
    [InlineData(BuildingType.Well, "Draw water")]
    [InlineData(BuildingType.Mill, "Grind grain")]
    [InlineData(BuildingType.Bakery, "Bake bread")]
    public void Each_workshop_has_its_work(BuildingType type, string words)
    {
        var place = _town.Building(type, 20, 20, 0, [.. BuildingKinds.Of(type, Civilization.Rome).Recipe!.In.Total == 0 ? [] : GoodKinds.All.Select(good => (good, BuildingKinds.Of(type, Civilization.Rome).Recipe!.In[good])), (Good.Wood, 1)]);
        var me = _town.Puppet(10, 10);
        Go(me, _town.World.Get<Building>(place)!.Door);
        Assert.Equal(words, Look(me).Choices[0].Text);
    }

    [Fact]
    public void A_place_that_lacks_goods_says_which()
    {
        var bakery = _town.Building(BuildingType.Bakery, 20, 20);
        var site = _town.Site(BuildingType.Hut, 40, 20);
        var me = _town.Puppet(10, 10);
        Go(me, _town.World.Get<Building>(bakery)!.Door);
        Assert.Contains("flour", Look(me).Why, StringComparison.Ordinal);
        Give(me, Good.Stone, 1);
        Assert.Equal("Bakery: it needs no stone", Look(me).Why);
        Go(me, _town.World.Get<Building>(site)!.Entrance);
        Give(me, Good.None, 0);
        Assert.Contains("6 logs and 6 bundles of straw", Look(me).Why, StringComparison.Ordinal);
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 6), (Good.Straw, 6))));
        Assert.Equal("Go in: Build (0%)", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal("Build (0%)", Look(me).Choices[0].Text);
        Press(me, 5_000);
        Assert.False(_town.World.Has<Site>(site));
    }

    [Fact]
    public void Without_an_axe_the_tree_says_where_one_is_and_the_store_offers_it_first()
    {
        _town.Tree(20, 20);
        var me = _town.Puppet(20, 20);
        var work = new Handwork(_town.World, English, me.Id);
        Hand Look() => work.Look(_town.World.Get<Position>(me)!, South);
        Assert.Equal("", Look().Tip);
        var store = _town.Building(BuildingType.Store, 30, 18, 1, (Good.Bread, 60), (Good.StoneAxe, 3), (Good.StonePick, 3), (Good.StoneFieldTools, 3));
        Assert.Equal("There is an axe in the store, 18 m away", Look().Tip);
        Go(me, _town.World.Get<Building>(store)!.Entrance);
        Assert.Equal("Take a stone axe", Look().Choices[0].Text);
        _town.Do(me, Look().Choices[0].Act);
        Go(me, new(20, 20));
        Assert.Equal("Chop the tree (2.5 times as fast with a stone axe)", Look().Choices[0].Text);
        Assert.Equal("", Look().Tip);
        _town.World.Set(me, Hands.Empty);
        Go(me, _town.World.Get<Building>(store)!.Entrance);
        Assert.Equal("Take 12 loaves", Look().Choices[0].Text);
    }

    [Fact]
    public void With_a_stone_or_a_log_in_the_hands_a_person_makes_a_tool_at_any_place()
    {
        var me = _town.Puppet(20, 20);
        string[] Tools() => [.. Look(me).Choices.Where(choice => choice.Act.Deed == Deed.MakeTool).Select(choice => choice.Text)];
        Assert.Empty(Tools());
        Give(me, Good.Stone, 1);
        Assert.Equal(["Make a stone axe by hand", "Make a stone pick by hand"], Tools());
        Give(me, Good.Wood, 1);
        Assert.Equal(["Make a wooden spade by hand", "Make a wooden hoe and sickle by hand", "Make a wooden hunting spear by hand"], Tools());
    }

    [Fact]
    public void A_full_store_says_so()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 80));
        var me = _town.Puppet(10, 10);
        Give(me, Good.Wood, 1);
        Go(me, _town.World.Get<Building>(store)!.Entrance);
        Assert.Equal("Store: no more room for wood", Look(me).Why);
        Assert.Equal("Put 1 log on the ground", Look(me).Choices[0].Text);
    }

    [Fact]
    public void A_store_offers_first_what_a_site_waits_for()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 5), (Good.Bread, 60));
        var me = _town.Puppet(10, 10);
        Go(me, _town.World.Get<Building>(store)!.Entrance);
        Assert.Equal("Take 12 loaves", Look(me).Choices[0].Text);
        _town.Site(BuildingType.Hut, 40, 20);
        Assert.StartsWith("Take 2 logs", Look(me).Choices[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_field_is_sown_grows_and_is_harvested()
    {
        var farm = _town.Farm(20, 20, 4);
        var plot = _town.World.Get<Field>(farm)!.Plot(0);
        var me = _town.Puppet(10, 10);
        _town.World.Set(me, _town.World.Get<Position>(plot)!);
        Assert.StartsWith("Sow", Look(me).Choices[0].Text, StringComparison.Ordinal);
        Press(me);
        Assert.Equal("The grain grows. It needs time", Look(me).Why);
        _town.World.Set(plot, _town.World.Get<Plot>(plot)! with { SownAt = 0, Fertility = 100_000 });
        Assert.StartsWith("Harvest", Look(me).Choices[0].Text, StringComparison.Ordinal);
        Press(me);
        Assert.Equal(1, _town.World.Get<Hands>(me)!.Holds(Good.Grain));
    }

    [Fact]
    public void A_demolition_can_be_done_by_hand_and_shows_how_far_it_is()
    {
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        _town.Order(new Demolish(hut.Id));
        _town.Run(1);
        var me = _town.Puppet(10, 10);
        Go(me, _town.World.Get<Building>(hut)!.Door);
        var work = new Handwork(_town.World, English, me.Id);
        Assert.Null(work.Progress());
        _town.Order(new Perform(me.Id, Look(me).Choices[0].Act));
        _town.Run(50);
        Assert.InRange(work.Progress()!.Value, 0.01f, 0.99f);
    }
}
