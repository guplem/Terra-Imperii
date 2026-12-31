using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Tests.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Pastimes;

// What people do in the open and at home: talk, play and sit at the fire.
public sealed class GroupTests
{
    private static double Apart(SmallTown town, Entity a, Entity b)
    {
        var (one, other) = (town.World.Get<Position>(a), town.World.Get<Position>(b));
        return Math.Sqrt(Math.Pow(one.X - other.X, 2) + Math.Pow(one.Z - other.Z, 2));
    }

    // The people of one place who stand or play there now, and the least distance between two of them.
    private static double Closest(SmallTown town, Deed deed)
    {
        var people = town.World.All<Doing>().Where(item => item.Component.Act.Deed == deed).Select(item => item.Entity).ToArray();
        return people.SelectMany((one, i) => people.Skip(i + 1).Select(other => Apart(town, one, other))).DefaultIfEmpty(double.MaxValue).Min();
    }

    [Fact]
    public void Neighbors_meet_and_talk_and_nobody_stands_in_another_one()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 30, 30);
        town.Building(BuildingType.Well, 40, 30);
        for (var i = 0; i < 12; i++)
        {
            town.Settler(20 + i, 40);
        }
        var largest = 0;
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            Assert.True(Closest(town, Deed.Talk) > 600, $"{Closest(town, Deed.Talk)} mm at {i}");
            largest = Math.Max(largest, town.World.All<Visit>().Where(item => item.Component.Spot != null)
                .GroupBy(item => item.Component.Spot).Select(group => group.Count()).DefaultIfEmpty(0).Max());
        }
        Assert.Equal(4, largest);
    }

    [Fact]
    public void Children_play_near_home_and_do_not_run_through_each_other()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 30, 30);
        var parents = town.Couple(28, 36);
        Entity[] children = [.. ((int[])[6, 9, 12]).Select((age, i) => town.Child(30 + i, 36, age, parents))];
        var together = 0;
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            together += children.All(child => town.Does(child) == Deed.Play) ? 1 : 0;
            Assert.True(Closest(town, Deed.Play) > 500, $"{Closest(town, Deed.Play)} mm at {i}");
            Assert.All(children.Where(child => town.Does(child) == Deed.Play), child =>
                Assert.True(Reach.Near(town.World.Get<Position>(child), SmallTown.At(31, 33), 20_000)));
        }
        Assert.True(together > 300, $"All three played for {together} ticks.");
        Assert.All((Entity[])[parents.Woman, parents.Man], parent => Assert.NotEqual(Deed.Play, town.Does(parent)));
    }

    // A child that runs has no way around a wall, so it runs only on the ground that the group looked at.
    [Fact]
    public void A_child_walks_to_the_game_and_runs_only_on_its_field()
    {
        var town = new SmallTown();
        var middle = SmallTown.At(40, 40);
        var child = town.Settler(42, 41, 9);
        town.World.Set(child, new Visit(Deed.Play, 0, 0, 1, middle));
        var played = 0;
        for (var i = 0; i < 300; i++)
        {
            town.Run(1);
            var at = Cell.Of(town.World.Get<Position>(child));
            if (town.Does(child) == Deed.Play)
            {
                played++;
                Assert.True(Math.Abs(at.C - 40) <= 1 && Math.Abs(at.R - 40) <= 1, $"{at} at {i}");
            }
        }
        Assert.True(played > 100);
    }

    [Fact]
    public void A_led_child_plays_only_where_it_stands_and_cannot_run_across_the_land()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 30, 30);
        var child = town.Child(30, 36, 9, town.Couple(28, 36));
        town.World.Set(child, new Controlled());
        var from = town.World.Get<Position>(child);

        town.Order(new Perform(child.Id, Act.Meet(Deed.Play, SmallTown.At(60, 60), 1_000)));
        town.Run(50);

        Assert.Equal(Refusal.TooFar, town.World.All<RefusedOrder>()[^1].Component.Reason);
        Assert.Equal(from, town.World.Get<Position>(child));

        town.Order(new Perform(child.Id, Act.Meet(Deed.Play, from, 1_000)));
        town.Run(50);
        Assert.Equal(Deed.Play, town.Does(child));
    }

    [Fact]
    public void A_group_avoids_roads_doors_trees_and_goods()
    {
        var town = new SmallTown();
        var hut = town.Building(BuildingType.Hut, 30, 30);
        for (var c = 24; c < 44; c++)
        {
            town.Building(BuildingType.Road, c, 35);
        }
        for (var i = 0; i < 30; i++)
        {
            town.Tree(26 + (i % 10), 37 + (i / 10));
        }
        for (var i = 0; i < 4; i++)
        {
            town.Settler(28 + i, 34);
        }
        var trees = town.World.All<Tree>().Select(item => Cell.Of(town.World.Get<Position>(item.Entity))).ToHashSet();
        var seen = 0;
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            foreach (var spot in town.World.All<Visit>().Select(item => item.Component.Spot).OfType<Position>().Select(Cell.Of))
            {
                seen++;
                Assert.NotEqual(35, spot.R);
                Assert.DoesNotContain(spot, trees);
                Assert.NotEqual(town.World.Get<Building>(hut).Entrance, spot);
            }
        }
        Assert.True(seen > 100);
    }

    // A quiet evening in a home with a temple near. The bodies need nothing.
    [Fact]
    public void After_work_the_people_go_out_once_and_then_the_family_sits_at_home_until_bed()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 30, 30);
        town.Building(BuildingType.Temple, 40, 26);
        var parents = town.Couple(30, 36);
        var child = town.Child(32, 36, 8, parents);
        town.WaitUntil(Clock.NightStart - 20);
        town.World.Remove<Joys>(parents.Woman);
        town.World.Remove<Joys>(parents.Man);
        List<Deed?> woman = [];
        var sat = 0;
        while (Clock.TimeOfDay(town.World.Now) < Clock.NightStart + (Calendar.TicksPerDay / 4))
        {
            if (town.Does(parents.Woman) != Deed.Rest)
            {
                town.World.Set(parents.Woman, Needs.Fresh);
            }
            town.Run(1);
            woman.Add(town.Does(parents.Woman));
            sat += town.Does(child) == Deed.Rest && town.IsIn(child, home.Id) ? 1 : 0;
        }
        Assert.Contains(Deed.Pray, woman);
        Assert.True(woman.LastIndexOf(Deed.Pray) < woman.IndexOf(Deed.Rest), string.Join(' ', woman.Distinct()));
        Assert.True(woman.LastIndexOf(Deed.Rest) < woman.LastIndexOf(Deed.Sleep));
        Assert.Equal(Deed.Sleep, woman[^1]);
        Assert.True(sat > 200, $"The child sat for {sat} ticks.");
    }

    [Fact]
    public void Nobody_goes_out_in_a_winter_evening_and_a_home_with_no_wood_goes_to_bed_at_once()
    {
        var town = new SmallTown();
        var (warm, cold) = (town.Building(BuildingType.Hut, 30, 30), town.Building(BuildingType.Hut, 36, 30));
        town.Building(BuildingType.Temple, 40, 20);
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart - 10);
        var (one, other) = (town.Settler(30, 36), town.Settler(37, 36));
        town.World.Set(one, new Resident(warm.Id));
        town.World.Set(other, new Resident(cold.Id));
        town.World.Set(warm, new Stock(Amounts.Of((Good.Wood, 9))));
        town.World.Set(cold, Stock.Empty);
        var rested = 0;
        for (var i = 0; i < 1_200; i++)
        {
            town.Run(1);
            Assert.NotEqual(Deed.Pray, town.Does(one));
            Assert.False(town.Does(other) is Deed.Pray or Deed.Rest);
            rested += town.Does(one) == Deed.Rest && Hearth.IsLit(town.World, warm) ? 1 : 0;
        }
        Assert.True(rested > 100, $"Somebody sat at the fire for {rested} ticks.");
    }

    [Fact]
    public void The_free_time_never_makes_the_people_tired()
    {
        var (town, _) = Hamlet(2, 4, (Good.Bread, 80));
        town.Building(BuildingType.Temple, 40, 20);
        town.Building(BuildingType.Market, 20, 20);
        for (var i = 0; i < 3 * Day; i++)
        {
            town.Run(1);
            Assert.All(town.World.All<Needs>().Where(_ => i % 50 == 0), item => Assert.True(item.Component.Sleep >= MoodSystem.Tired, $"{item} at {i}"));
        }
    }
}
