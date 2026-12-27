using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Trails;
using Xunit;

namespace Terra.Sim.Tests.Trails;

public sealed class TrailTests
{
    private static readonly Cell Middle = new(20, 20);

    // One person goes along a row of cells, and comes back.
    private static SmallTown Walked(int times)
    {
        var town = new SmallTown();
        var person = town.Puppet(10, 20);
        for (var i = 0; i < times; i++)
        {
            town.Do(person, Act.WalkTo(SmallTown.At(30, 20)));
            town.Do(person, Act.WalkTo(SmallTown.At(10, 20)));
        }
        return town;
    }

    private static int Wear(SmallTown town) => WornGround.Of(town.World).At(Middle);

    [Fact]
    public void Many_feet_wear_the_grass_more_than_a_few_and_only_where_they_go()
    {
        var (few, many) = (Walked(1), Walked(12));
        Assert.InRange(Wear(few), 1, 100);
        Assert.True(Wear(many) > 4 * Wear(few), $"{Wear(few)} and {Wear(many)}");
        Assert.Equal(0, WornGround.Of(many.World).At(new(20, 26)));
        Assert.All(WornGround.Of(many.World).Patches.SelectMany(patch => patch.Wear), wear => Assert.InRange(wear, 0, WornGround.Most));
    }

    [Fact]
    public void A_stroll_with_no_aim_makes_no_path()
    {
        var town = new SmallTown();
        town.Do(town.Person(10, 20), Act.WalkTo(SmallTown.At(30, 20)));
        Assert.Empty(WornGround.Of(town.World).Patches);
    }

    [Fact]
    public void People_who_walk_side_by_side_make_one_path()
    {
        var town = Walked(4);
        var before = Wear(town);
        town.Do(town.Puppet(10, 21), Act.WalkTo(SmallTown.At(30, 21)));
        var worn = WornGround.Of(town.World);
        Assert.Equal(0, Enumerable.Range(12, 16).Sum(column => worn.At(new(column, 21))));
        Assert.True(Enumerable.Range(12, 16).Sum(column => worn.At(new(column, 20))) > 0 && before > 0);
    }

    [Fact]
    public void Nobody_wears_the_ground_under_a_new_house()
    {
        var town = Walked(4);
        var store = town.World.Get<Building>(town.Building(BuildingType.Store, 18, 16));
        var under = store.Cells().Where(cell => WornGround.Of(town.World).At(cell) > 0).ToList();
        Assert.NotEmpty(under);
        var before = under.Sum(cell => WornGround.Of(town.World).At(cell));
        var beside = store.Cells().Max(cell => cell.R) + 1;
        town.Do(town.Puppet(12, beside), Act.WalkTo(SmallTown.At(28, beside)));
        Assert.True(under.Sum(cell => WornGround.Of(town.World).At(cell)) <= before);
    }

    [Fact]
    public void A_path_beside_a_new_road_heals_while_people_walk_on_the_road()
    {
        var town = Walked(8);
        var before = Wear(town);
        for (var column = 8; column < 33; column++)
        {
            town.Building(BuildingType.Road, column, 21);
        }
        var person = town.Puppet(10, 21);
        for (var i = 0; i < 80; i++)
        {
            town.Do(person, Act.WalkTo(SmallTown.At(i % 2 == 0 ? 30 : 10, 21)));
        }
        Assert.InRange(Wear(town), 0, before * 2 / 5);
        Assert.Equal(0, WornGround.Of(town.World).At(new(20, 21)));
    }

    [Fact]
    public void The_feet_beside_a_road_do_not_wear_the_old_path_under_it()
    {
        var town = Walked(4);
        for (var column = 8; column < 33; column++)
        {
            town.Building(BuildingType.Road, column, 20);
        }
        town.Do(town.Puppet(12, 21), Act.StrideTo(SmallTown.At(28, 21)));
        Assert.True(Enumerable.Range(13, 14).Sum(column => WornGround.Of(town.World).At(new(column, 21))) > 0);
    }

    [Fact]
    public void A_patrol_a_move_order_and_a_family_that_leaves_have_an_aim()
    {
        Action<SmallTown, Entity>[] aims =
        [
            (town, person) => town.Order(new StartDuty(person.Id, DutyKind.Patrol, 0, new([new(10, 20), new(30, 20)]))),
            (town, person) => town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(30, 20)))),
            (town, person) => town.World.Set(person, new Leaving(SmallTown.At(30, 20), town.World.Now)),
        ];
        Assert.All(aims, aim =>
        {
            var town = new SmallTown();
            aim(town, town.Person(10, 20));
            town.Run(200);
            Assert.NotEmpty(WornGround.Of(town.World).Patches);
        });
    }

    [Fact]
    public void Somebody_who_stands_still_wears_nothing()
    {
        var town = new SmallTown();
        town.Do(town.Person(20, 20), Act.Wait(300));
        Assert.Empty(WornGround.Of(town.World).Patches);
    }

    [Fact]
    public void A_path_that_nobody_uses_heals_and_leaves_nothing_in_the_save()
    {
        var town = Walked(12);
        var worn = Wear(town);
        // Else the free person goes for a walk now and then.
        town.World.Destroy(town.World.All<Citizen>().Single().Entity);
        town.Run(Calendar.TicksPerDay);
        Assert.InRange(Wear(town), 1, worn * 3 / 4);
        town.Run(2 * Calendar.TicksPerYear);
        Assert.Empty(WornGround.Of(town.World).Patches);
    }

    [Fact]
    public void An_earlier_copy_of_the_world_keeps_its_own_ground()
    {
        // The screen and a save read a copy while the rules go on.
        var town = Walked(3);
        var (copy, hash) = (town.World.Copy([]), town.World.StateHash());
        town.Do(town.Puppet(10, 20), Act.WalkTo(SmallTown.At(30, 20)));
        Assert.Equal(hash, copy.StateHash());
        Assert.NotEqual(WornGround.Of(copy).ToString(), WornGround.Of(town.World).ToString());
    }

    [Fact]
    public void Each_cell_has_its_own_place_in_the_patches()
    {
        Cell[] cells = [new(0, 0), new(15, 15), new(16, 0), new(0, 16), new(511, 300)];
        foreach (var cell in cells)
        {
            var corner = new WornPatch(WornPatch.NumberOf(cell), []).Corner;
            Assert.Equal(cell, new Cell(corner.C + (WornPatch.PlaceOf(cell) % WornPatch.Side), corner.R + (WornPatch.PlaceOf(cell) / WornPatch.Side)));
        }
    }

    [Fact]
    public void After_a_year_paths_join_the_homes_with_the_well_and_the_store()
    {
        // Eight people wear only just enough grass. A cart takes some of their walks away.
        var town = new SmallTown();
        MaizePeople.Settle(town);
        var store = town.Building(BuildingType.Store, 32, 18, 0, (Good.Wood, 60), (Good.Bread, 200));
        var well = town.Building(BuildingType.Well, 18, 34);
        Entity[] homes = [town.Building(BuildingType.Hut, 16, 18), town.Building(BuildingType.Hut, 22, 18)];
        for (var i = 0; i < 8; i++)
        {
            town.World.Set(town.Person(20 + (i % 4), 26), Needs.Fresh);
        }
        town.Run(Calendar.TicksPerYear);
        var reached = Trodden(town, homes[0]);
        Assert.All([homes[1], well, store], place => Assert.Contains(town.World.Get<Building>(place).Entrance, reached));
        Assert.InRange(reached.Count, 20, 300);
    }

    // All cells that a clear path joins with the door of a building.
    private static HashSet<Cell> Trodden(SmallTown town, Entity from)
    {
        // The picture draws the first feet the most, so this is already a line in the grass. A higher limit holds only
        // with the luck of one seed.
        const int seen = 20;
        var worn = WornGround.Of(town.World);
        var start = town.World.Get<Building>(from).Entrance;
        var (found, next) = (new HashSet<Cell> { start }, new Queue<Cell>([start]));
        while (next.TryDequeue(out var cell))
        {
            for (var i = 0; i < 9; i++)
            {
                var beside = new Cell(cell.C - 1 + (i % 3), cell.R - 1 + (i / 3));
                if (worn.At(beside) >= seen && found.Add(beside))
                {
                    next.Enqueue(beside);
                }
            }
        }
        return found;
    }
}
