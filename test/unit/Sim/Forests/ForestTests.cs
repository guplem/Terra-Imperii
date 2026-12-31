using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Forests;

public sealed class ForestTests
{
    private const int FourDays = Calendar.FourDays;

    // The tree stands south of the person, so it falls to the south.
    private static Entity Cut(SmallTown town, int c, int r)
    {
        var tree = town.Tree(c, r);
        Fells.Start(town.World, tree, SmallTown.At(c, r - 1), 0);
        return tree;
    }

    [Fact]
    public void A_tree_falls_away_from_the_person_and_then_its_logs_lie_beside_the_stump()
    {
        var town = new SmallTown();
        var tree = town.Tree(20, 20);
        var me = town.Puppet(20, 19);
        town.Do(me, Act.WalkTo(tree));
        town.Do(me, Act.Work(Deed.Chop, tree));
        Assert.False(town.World.Has<Tree>(tree));
        Assert.True(town.World.Get<Falling>(tree).AlongZ > 900);
        Assert.Empty(town.World.All<Pile>());
        town.Run(Falling.Ticks);
        Assert.False(town.World.Has<Falling>(tree));
        var (pile, logs) = Assert.Single(town.World.All<Pile>());
        Assert.Equal((Good.Wood, 4), (logs.Good, logs.Amount));

        // Beside the middle of the trunk, which lies to the south, and with the logs along it.
        var (foot, place) = (town.World.Get<Position>(tree), town.World.Get<Position>(pile));
        Assert.InRange(Math.Abs(place.X - foot.X), 1_300, 1_900);
        Assert.InRange(place.Z - foot.Z, 1_900, 2_500);
        Assert.True(town.World.Get<Laid>(pile).AlongZ > 900);
    }

    [Fact]
    public void Wheels_go_around_a_stump_until_its_wood_is_gone()
    {
        var town = new SmallTown();
        var stump = Cut(town, 20, 20);
        int Cost(Travel travel) => new Ways(travel).Cost(town.World, new(20, 20));
        town.Run(Falling.Ticks + 1);
        Assert.Equal(0, Cost(Travel.Wheels));
        Assert.True(Cost(Travel.Feet) > 0);
        town.Run(FourDays);
        Assert.True(town.World.Has<Rotten>(stump));
        Assert.True(Cost(Travel.Wheels) > 0);
    }

    [Fact]
    public void The_logs_of_each_tree_lie_apart_from_all_other_piles()
    {
        var town = new SmallTown();
        for (var i = 0; i < 12; i++)
        {
            Cut(town, 20 + (i % 4 * 4), 20 + (i / 4 * 4));
            town.Run(Falling.Ticks + 1);
        }
        var places = town.World.All<Pile>().Select(item => town.World.Get<Position>(item.Entity)).ToArray();
        Assert.Equal(12, places.Length);
        Assert.All(places, place => Assert.Single(places, other => Reach.Near(place, other, 2_000)));
    }

    [Fact]
    public void The_logs_come_to_the_place_that_the_picture_knew()
    {
        var town = new SmallTown();
        var tree = Cut(town, 20, 20);
        town.Run(Falling.Ticks - 30);
        var place = Fells.PilePlace(town.World, tree);
        town.Run(40);
        Assert.Equal(place, town.World.Get<Position>(Assert.Single(town.World.All<Pile>()).Entity));
    }

    [Fact]
    public void Nobody_goes_to_the_stump_when_another_person_cut_the_tree()
    {
        var town = new SmallTown();
        var tree = town.Tree(20, 20);
        town.World.Set(tree, new WorkDone(Timber.Work(town.World.Get<Tree>(tree)) - 500));
        Entity[] people = [town.Person(20, 18), town.Person(50, 20), town.Person(20, 50)];
        foreach (var person in people)
        {
            town.Order(new Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        }
        town.Until(() => town.World.Has<Falling>(tree), 3_000);
        town.Run(3);

        // The last two were on their way.
        foreach (var person in people.Skip(1))
        {
            Assert.False(town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Walk && doing.Act.Target == tree.Id);
            Assert.False(town.World.TryGet<Errand>(person, out var errand) && errand.To == tree.Id);
        }
        town.Run(Falling.Ticks);
        Assert.DoesNotContain(town.World.All<Errand>(), item => item.Component.Kind == ErrandKind.Chop);
    }

    [Fact]
    public void A_new_house_takes_the_young_trees_out_of_its_yard()
    {
        var town = new SmallTown();
        Entity Young(int c, int r)
        {
            var young = town.World.Create();
            town.World.Set(young, SmallTown.At(c, r));
            town.World.Set(young, new Sapling(TreeKind.Pine, 1000, 0, 0));
            return young;
        }
        var (beside, away, atRoad) = (Young(28, 30), Young(20, 30), Young(41, 50));
        town.Site(BuildingType.WoodCamp, 30, 30);
        town.Building(BuildingType.Road, 40, 50);
        Assert.False(town.World.Has<Position>(beside));
        Assert.True(town.World.Has<Sapling>(away));
        Assert.True(town.World.Has<Sapling>(atRoad));
    }

    [Fact]
    public void A_worker_waits_until_the_tree_lies_and_then_carries_the_first_log()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30);
        var tree = town.Tree(20, 20);
        var person = town.Person(20, 18);

        // Other work, which must wait too.
        Piles.Drop(town.World, SmallTown.At(40, 20), Good.Stone, 4);
        town.Order(new Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        town.Until(() => town.World.Has<Falling>(tree), 3_000);
        town.Run(2);
        var here = town.World.Get<Position>(person);
        town.Run(Falling.Ticks - 10);
        Assert.Equal(here, town.World.Get<Position>(person));
        town.Until(() => town.World.Get<Hands>(person).Load == Good.Wood, 100);
    }

    [Fact]
    public void A_tree_does_not_fall_on_a_house_or_on_another_tree()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 18, 22);
        var tree = Cut(town, 20, 20);
        Assert.True(town.World.Get<Falling>(tree).AlongZ < 900);
        town.Tree(40, 42);
        var other = Cut(town, 40, 40);
        Assert.True(town.World.Get<Falling>(other).AlongZ < 900);
    }

    [Fact]
    public void A_new_tree_grows_where_the_old_one_stood()
    {
        var town = new SmallTown();
        town.Tree(26, 20);
        var tree = Cut(town, 20, 20);
        town.Run(FourDays - 100);
        Assert.True(town.World.Get<Stump>(tree).Stands(town.World.Now));
        town.Run(200);
        Assert.False(town.World.Has<Stump>(tree));
        Assert.True(town.World.Get<Sapling>(tree).Grown(town.World.Now) < 100);
        town.Run(3 * Calendar.TicksPerDay);
        Assert.InRange(town.World.Get<Sapling>(tree).Grown(town.World.Now), 400, 600);
        
        // Three warm days, and perhaps a whole winter between them.
        town.Run((3 * Calendar.TicksPerDay) + Calendar.TicksPerSeason + 100);
        Assert.False(town.World.Has<Sapling>(tree));
        Assert.InRange(town.World.Get<Tree>(tree).SizePermille, 750, 1250);
    }

    [Fact]
    public void A_cut_wood_grows_again_from_its_edge_and_two_computers_agree()
    {
        SmallTown Play()
        {
            var town = new SmallTown();
            town.Tree(2, 32);
            for (var i = 0; i < 24; i++)
            {
                // More than 60 m wide, so the last trees need a seed of the first ones.
                Cut(town, 8 + (i / 3 * 4), 28 + (i % 3 * 4));
            }
            return town;
        }
        var (one, other) = (Play(), Play());
        one.Run((4 * FourDays) + 2_000);
        other.Run((4 * FourDays) + 2_000);
        var part = one.World.All<Tree>().Count;
        Assert.InRange(part, 5, 24);
        Assert.Equal(one.World.StateHash(), other.World.StateHash());
        one.Run(5 * FourDays);
        Assert.Equal(25, one.World.All<Tree>().Count);
    }

    [Fact]
    public void No_tree_grows_in_a_yard_or_far_from_all_trees()
    {
        var town = new SmallTown();
        town.Tree(10, 10);
        var alone = Cut(town, 50, 50);
        var beside = Cut(town, 18, 10);
        town.Building(BuildingType.Well, 20, 10);
        town.Run(2 * FourDays);
        Assert.True(town.World.Has<Stump>(alone));
        Assert.True(town.World.Has<Stump>(beside));
        Assert.Empty(town.World.All<Sapling>());
    }

    [Fact]
    public void A_road_a_site_and_a_field_take_the_place_of_stumps_and_young_trees()
    {
        var town = new SmallTown();
        var stump = Cut(town, 20, 20);
        town.Run(Falling.Ticks + 1);
        var young = town.World.Create();
        town.World.Set(young, SmallTown.At(30, 30));
        town.World.Set(young, new Sapling(TreeKind.Pine, 1000, 0, 0));
        town.Building(BuildingType.Road, 20, 20);
        town.Site(BuildingType.WoodCamp, 30, 30);
        Assert.Empty(town.World.All<Stump>());
        Assert.Empty(town.World.All<Sapling>());
        Assert.False(town.World.Has<Position>(stump));
    }

    [Fact]
    public void The_logs_of_a_tree_that_falls_on_a_new_site_are_not_lost()
    {
        var town = new SmallTown();
        var tree = Cut(town, 30, 30);
        town.Site(BuildingType.WoodCamp, 30, 30);
        town.Run(Falling.Ticks + 1);
        Assert.Equal(4, town.Total(Good.Wood));
        Assert.False(town.World.Has<Position>(tree));
    }
}
