using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deposits;

public sealed class DiggingTests
{
    // A poor zone in the west and a rich one in the east. The village is between them.
    private static SmallTown Between(int west, int east) => WithZones((c, _) => c < 16 ? (1, 10) : c >= 48 ? (2, 100) : (0, 0), west, east);

    private static SmallTown WithZones(Func<int, int, (int, int)> zones, int west, int east)
    {
        var town = new SmallTown(ground: (c, r) => zones(c, r).Item1 > 0 ? Ground.Stone : Ground.Grass, zones: zones);
        town.Deposit(1, west, heart: SmallTown.At(8, 30));
        town.Deposit(2, east, heart: SmallTown.At(56, 30));
        return town;
    }

    private static Notice? Find(SmallTown town, NoticeKind kind) =>
        town.World.All<Notice>().Select(item => item.Component).SingleOrDefault(notice => notice.Kind == kind);

    private static int Left(SmallTown town, int zone) => town.World.All<Deposit>().Single(item => item.Component.Zone == zone).Component.Left;

    [Fact]
    public void People_walk_to_two_quarries_and_the_one_on_rich_ground_gives_more()
    {
        var town = Between(1_000, 1_000);
        Entity[] quarries = [.. ((int[])[6, 52]).Select(c => town.Building(BuildingType.Quarry, c, 28, 0, (Good.StonePick, 1)))];
        foreach (var quarry in quarries)
        {
            var person = town.Person(32, 32);
            town.World.Set(person, new Job(quarry.Id, true));
        }
        town.Run(3_000);
        // Nobody carries it away without a store, so all stones are still there or in a hand.
        var (poor, rich) = (1_000 - Left(town, 1), 1_000 - Left(town, 2));
        Assert.True(poor >= 3, $"{poor}");
        Assert.True(rich >= 2 * poor, $"poor {poor}, rich {rich}");
        Assert.Equal(poor + rich, town.Total(Good.Stone));
        Assert.True(Digging.Pace(town.World, town.World.Get<Building>(quarries[1])) > 100);
        Assert.True(Digging.Pace(town.World, town.World.Get<Building>(quarries[0])) < 100);
    }

    [Fact]
    public void A_zone_gets_empty_after_a_notice_and_the_people_find_other_work()
    {
        var town = Between(20, 1_000);
        var quarry = town.Building(BuildingType.Quarry, 6, 28, 0, (Good.StonePick, 3));
        var store = town.Building(BuildingType.Store, 24, 28, 0, (Good.Bread, 80), (Good.Wood, 30));
        town.Building(BuildingType.Well, 32, 28);
        for (var i = 0; i < 4; i++)
        {
            town.Settler(24 + i, 36);
        }
        town.Until(() => Find(town, NoticeKind.LittleLeftToDig) != null, 20_000);
        Assert.InRange(Left(town, 1), 1, 4);
        Assert.Equal(quarry.Id, Find(town, NoticeKind.LittleLeftToDig)!.Place);
        Assert.Null(Find(town, NoticeKind.NothingLeftToDig));

        town.Until(() => Find(town, NoticeKind.NothingLeftToDig) != null, 20_000);
        Assert.Equal((0, 20), (Left(town, 1), town.Total(Good.Stone)));
        Assert.Null(Find(town, NoticeKind.LittleLeftToDig));
        Assert.Equal(Severity.Warning, Find(town, NoticeKind.NothingLeftToDig)!.Severity);
        Assert.Equal(Refusal.DugOut, Placement.Check(town.World, new(BuildingType.Quarry, 6, 40, 0), Ownership.FirstCity));

        // The city goes on: it still wants stone, and another quarry gets the people.
        var next = town.Building(BuildingType.Quarry, 50, 28, 0, (Good.StonePick, 3));
        town.Until(() => town.World.All<Job>().Any(item => item.Component.Workplace == next.Id), 3_000);
        town.Until(() => town.Stored(store, Good.Stone) > 20, 20_000);
        Assert.DoesNotContain(town.World.All<Doing>(), item => item.Component.Act.Deed == Deed.Dig && item.Component.Act.Target == quarry.Id);
        Assert.Equal(Severity.Info, Find(town, NoticeKind.NothingLeftToDig)!.Severity);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void Nobody_gets_a_job_in_an_empty_quarry(int left, bool isNeeded)
    {
        var town = Between(left, 1_000);
        town.Building(BuildingType.Store, 24, 28);
        Assert.Equal(isNeeded, Supply.IsNeeded(town.World, town.Building(BuildingType.Quarry, 6, 28)));
    }

    [Fact]
    public void With_endless_materials_a_small_zone_gives_for_ever()
    {
        var town = Between(5, 5);
        town.World.Set(town.World.All<Land>().Single().Entity, new GameChoices { Materials = Materials.Endless });
        var quarry = town.Building(BuildingType.Quarry, 6, 28, 0, (Good.StonePick, 1));
        town.World.Set(town.Person(10, 34), new Job(quarry.Id, true));
        town.Until(() => town.Total(Good.Stone) > 9, 20_000);
        Assert.Equal(5, Left(town, 1));
        Assert.Null(Find(town, NoticeKind.LittleLeftToDig));
    }

    [Fact]
    public void A_quarry_stands_in_one_zone_and_not_over_its_border()
    {
        var town = WithZones((c, _) => c < 16 ? (1, 50) : c < 32 ? (2, 50) : (0, 0), 100, 100);
        Refusal At(int column) => Placement.Check(town.World, new(BuildingType.Quarry, column, 20, 0), Ownership.FirstCity);
        Assert.Equal((Refusal.None, Refusal.None), (At(4), At(20)));
        Assert.Equal((Refusal.NeedsStone, Refusal.NeedsStone, Refusal.NeedsStone), (At(13), At(30), At(40)));
    }

    // Small lands of the tests and the lands of old saves.
    [Fact]
    public void A_land_with_no_zones_has_stone_without_an_end()
    {
        var town = new SmallTown(ground: (c, _) => c < 16 ? Ground.Stone : Ground.Grass);
        var place = new Building(BuildingType.Quarry, 4, 20, 0);
        Assert.Equal(Refusal.None, Placement.Check(town.World, place, Ownership.FirstCity));
        Assert.Equal((100, true, 7), (Digging.Pace(town.World, place), Digging.IsEndless(town.World), Digging.Take(town.World, place, 7)));
    }
}
