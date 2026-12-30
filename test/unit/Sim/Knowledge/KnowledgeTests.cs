using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Knowledge;

public sealed class KnowledgeTests
{
    private static SmallTown New() => new();

    // The city knows these, and nobody held them before.
    private static void Teach(SmallTown town, params Piece[] pieces) => KnowledgeRules.Change(town.World, 0, known => pieces.Aggregate(known, (all, piece) =>
        all.With(new(piece, Learning.Full, Way.School, town.World.Now, null, Holders.None))));

    private static int Progress(SmallTown town, Piece piece) => KnowledgeRules.Of(town.World)?.Find(piece)?.Progress ?? 0;

    private static bool Has(SmallTown town, NoticeKind kind) => town.World.All<Notice>().Any(item => item.Component.Kind == kind);

    private static Refusal Place(SmallTown town, BuildingType type) => Placement.Check(town.World, new(type, 20, 20, 0), Ownership.FirstCity);

    [Fact]
    public void Only_the_better_houses_wait_for_knowledge_and_a_school_never_does()
    {
        var town = New();
        town.Run(1);
        BuildingType[] closed = [BuildingType.TimberHouse, BuildingType.Store, BuildingType.Farm, BuildingType.TimberTemple, BuildingType.BrickHouse, BuildingType.Temple, BuildingType.Market,
            BuildingType.Well, BuildingType.Kiln, BuildingType.Warehouse, BuildingType.EstateFarm, BuildingType.Granary, BuildingType.Armory];
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => type is not (BuildingType.Quarry or BuildingType.BlockQuarry or BuildingType.ClayPit or BuildingType.Footbridge or BuildingType.StoneBridge)))
        {
            Assert.Equal(closed.Contains(type) ? Refusal.NotKnown : Refusal.None, Place(town, type));
        }
        var hut = town.Building(BuildingType.Hut, 40, 40);
        Assert.Equal(Refusal.NotKnown, Demolishing.CheckReplace(town.World, hut, BuildingType.BrickHouse));
        Teach(town, Piece.Bricks);
        Assert.Equal(Refusal.None, Demolishing.CheckReplace(town.World, hut, BuildingType.BrickHouse));
        Assert.Equal(Refusal.None, Place(town, BuildingType.BrickHouse));
    }

    // A small class with a teacher, in a town with enough food.
    private static (SmallTown Town, Entity School) Class(int pupils = 3)
    {
        var town = New();
        town.Building(BuildingType.Store, 30, 24, 0, (Good.Bread, 80), (Good.Grain, 80), (Good.Wood, 80));
        town.Building(BuildingType.Well, 36, 24);
        var school = town.Building(BuildingType.School, 30, 34, 2, (Good.Bread, 16), (Good.Wood, 4));
        town.World.Set(town.Settler(30, 32), new Job(school.Id, true));
        for (var i = 0; i < pupils; i++)
        {
            town.Settler(31 + i, 32, 8);
        }
        return (town, school);
    }

    [Fact]
    public void A_school_opens_the_brick_house_with_lessons_that_cost_bread_and_wood()
    {
        var (town, school) = Class(6);
        town.Run(1);
        town.Order(new Study(Piece.Bricks));
        var (bread, wood) = (town.Total(Good.Bread), town.Total(Good.Wood));
        town.Until(() => Progress(town, Piece.Mortar) > 0, Day / 2);
        Assert.Equal((1, 1), (bread - town.Total(Good.Bread), wood - town.Total(Good.Wood)));
        Assert.Equal(0, Progress(town, Piece.SeedRows)); // The wish needs mortar first, and nothing else.
        Teach(town, Piece.Mortar);
        town.Until(() => KnowledgeRules.Knows(town.World, Piece.Bricks), 5 * Day);
        var piece = KnowledgeRules.Of(town.World)!.Find(Piece.Bricks)!;
        Assert.Equal((Way.School, HireSystem.Workers(town.World, school)[0].Id), (piece.By, piece.Finder!.Person));
        Assert.Contains(piece.Finder.Person, piece.Holders.People);
        Assert.Equal(Piece.None, KnowledgeRules.Of(town.World)!.Study);
        Assert.True(Has(town, NoticeKind.Learned));
        Assert.Equal(Refusal.None, Place(town, BuildingType.BrickHouse));
    }

    [Fact]
    public void Nobody_teaches_an_empty_room_and_more_pupils_make_a_lesson_faster()
    {
        int Ticks(int pupils)
        {
            var (town, _) = Class(pupils);
            return town.Until(() => KnowledgeRules.Of(town.World)?.Pieces.Items.Any(item => item.By == Way.School) == true, Day);
        }
        Assert.True(Ticks(1) > Ticks(6) * 3 / 2);
        var (empty, school) = Class(0);
        empty.Run(1_500);
        Assert.Equal((16, 8), (empty.Stored(school, Good.Bread), empty.Stored(school, Good.Wood)));
    }

    [Fact]
    public void A_hungry_city_brings_no_bread_to_the_school()
    {
        var (town, school) = Class();
        town.Building(BuildingType.Hut, 44, 44);
        Assert.True(Storage.Wants(town.World, school, Good.Bread));
        foreach (var (entity, _) in town.World.All<Stock>())
        {
            town.World.Set(entity, Stock.Empty);
        }
        Assert.False(Storage.Wants(town.World, school, Good.Bread));
        Assert.True(Storage.Wants(town.World, school, Good.Wood));

        // The notice of the player also counts the logs of the open sites. The school stops only for a home that can get cold.
        town.World.Set(town.World.Create(), new Notice(NoticeKind.LittleFuel, Severity.Warning, new(0, 0), 0, 3, 0, 0));
        Assert.True(Storage.Wants(town.World, school, Good.Wood));
        town.WaitUntil(Day);
        foreach (var (entity, _) in town.World.All<Stock>())
        {
            town.World.Set(entity, Stock.Empty);
        }
        Assert.False(Storage.Wants(town.World, school, Good.Wood));
    }

    [Fact]
    public void The_player_can_send_an_adult_to_a_lesson_but_not_to_a_full_school()
    {
        var (town, school) = Class(0);
        town.Run(1);
        var adult = town.Settler(31, 32);
        Assert.True(Schools.HasSeat(town.World, school, adult));
        town.Order(new Send(adult.Id, new(ErrandKind.Learn, school.Id)));
        town.Until(() => Schools.Pupils(town.World, school).Contains(adult), 400);
        for (var i = 0; i < Schools.Seats; i++)
        {
            town.World.Set(town.Settler(40, 40), new Doing(new(Deed.Learn, school.Id), 0, 9_999));
        }
        Assert.False(Schools.HasSeat(town.World, school, town.Settler(31, 32)));
    }

    [Theory]
    [InlineData(Piece.Bricks, BuildingType.BrickHouse)]
    [InlineData(Piece.Arch, BuildingType.Temple)]
    public void Builders_who_build_much_open_a_building(Piece piece, BuildingType opens)
    {
        var town = New();
        var mason = town.Settler(30, 30);
        town.Run(1);
        Teach(town, Piece.Mortar, Piece.Wedges);
        var kind = Books.Row(Civilization.Rome, piece);
        town.World.Set(mason, Skills.None.After(Skill.Building, 100));
        Discovery.Practice(town.World, mason, Skill.Building, kind.Practice / 2);
        Assert.InRange(Progress(town, piece), (Learning.Full / 2) - 1, Learning.Full / 2);
        Assert.Equal(Refusal.NotKnown, Place(town, opens));
        Discovery.Practice(town.World, mason, Skill.Building, kind.Practice);
        var found = KnowledgeRules.Of(town.World)!.Find(piece)!;
        Assert.Equal((Way.Practice, mason.Id), (found.By, found.Finder!.Person));
        Assert.Equal(Refusal.None, Place(town, opens));
    }

    [Fact]
    public void Real_work_is_the_practice()
    {
        var town = New();
        town.Building(BuildingType.Bakery, 30, 30, 0, (Good.Flour, 4), (Good.Water, 4), (Good.Wood, 1));
        town.Person(30, 36);
        town.Person(31, 36);
        town.Until(() => Progress(town, Piece.DomeOven) > 0, 2_000);
        Assert.Equal(0, Progress(town, Piece.Millstones));
    }

    [Fact]
    public void A_skilled_person_has_an_idea_and_a_beginner_has_none()
    {
        var town = New();
        var baker = town.Settler(30, 30);
        town.Run(1);
        void Think()
        {
            for (var i = 0; i < 400; i++)
            {
                Discovery.Think(town.World, KnowledgeRules.Of(town.World)!);
            }
        }
        Think();
        Assert.Empty(KnowledgeRules.Of(town.World)!.Pieces.Items);
        town.World.Set(baker, Skills.None.After(Skill.Baking, 6_000));
        while (Progress(town, Piece.DomeOven) == 0)
        {
            Discovery.Think(town.World, KnowledgeRules.Of(town.World)!);
        }
        Assert.Equal(Learning.Full / 4, Progress(town, Piece.DomeOven));
        // The page of the knowledge has the idea. Only the idea of a person whom the player remembers is news.
        Assert.False(Has(town, NoticeKind.NewIdea));
        town.World.Set(baker, new Remembered());
        while (!Has(town, NoticeKind.NewIdea))
        {
            Discovery.Think(town.World, KnowledgeRules.Of(town.World)!);
        }
        var news = town.World.All<Notice>().First(item => item.Component.Kind == NoticeKind.NewIdea).Component;
        Assert.Equal((baker.Id, Piece.DomeOven), (news.Place, news.Piece));
        Think();
        var oven = KnowledgeRules.Of(town.World)!.Find(Piece.DomeOven)!;
        Assert.Equal((Way.Idea, baker.Id, true), (oven.By, oven.Finder!.Person, oven.IsKnown));
    }

    [Fact]
    public void A_better_oven_gives_more_bread_from_the_same_flour()
    {
        var town = New();
        var bakery = town.Building(BuildingType.Bakery, 30, 30, 0, (Good.Flour, 1), (Good.Water, 1), (Good.Wood, 1));
        town.Run(1);
        Teach(town, Piece.DomeOven, Piece.Accounts, Piece.ThreshingFloor);
        var me = town.Puppet(31, 34);
        town.Do(me, Act.WalkTo(bakery));
        town.Do(me, Act.Enter(bakery));
        town.Do(me, Act.Work(Deed.Bake, bakery));
        Assert.Equal(9, town.Stored(bakery, Good.Bread));
        Assert.Equal((8, 9), (Gains.Shown(Gain.Bread, 100, Civilization.Rome), Gains.Shown(Gain.Bread, 120, Civilization.Rome)));
        Assert.Equal(100, Storage.Limit(town.World, town.Building(BuildingType.Store, 10, 10), Good.Wood));
        Assert.Equal(60, Storage.Limit(town.World, town.Building(BuildingType.Farm, 40, 10), Good.Grain));
    }

    [Theory]
    [InlineData(Piece.FrameSaw, Deed.Build, 110)]
    [InlineData(Piece.SeedRows, Deed.Sow, 125)]
    [InlineData(Piece.Mortar, Deed.Build, 120)]
    [InlineData(Piece.Mortar, Deed.Demolish, 100)]
    public void A_better_way_of_work_makes_only_its_own_work_faster(Piece piece, Deed deed, int percent)
    {
        var town = New();
        var person = town.Person(30, 30);
        var tree = town.Tree(31, 30);
        town.Run(1);
        var before = ActionRules.Work(town.World, person, new(deed, tree.Id));
        Teach(town, piece);
        Assert.Equal(before * percent / 100, ActionRules.Work(town.World, person, new(deed, tree.Id)));
    }

    [Fact]
    public void An_old_save_knows_what_it_built_and_what_that_needs()
    {
        // No system ran yet, so the city has no knowledge, as in an old save.
        var town = New();
        town.Settler(30, 30);
        town.Building(BuildingType.BrickHouse, 20, 20);
        town.Site(BuildingType.Market, 30, 40);
        var world = town.World.Copy(GameRules.Systems());
        Assert.Null(KnowledgeRules.Of(world));
        world.Tick();
        var known = KnowledgeRules.Of(world)!;
        Assert.Equal([Piece.Mortar, Piece.Bricks, Piece.Weights], known.Pieces.Items.Select(item => item.Piece));
        Assert.Equal(Refusal.NotKnown, Placement.Check(world, new(BuildingType.Temple, 44, 44, 0), Ownership.FirstCity));
        Assert.Equal(Refusal.None, Placement.Check(world, new(BuildingType.BrickHouse, 44, 44, 0), Ownership.FirstCity));
    }

    [Fact]
    public void A_city_warns_a_long_time_before_it_forgets_and_half_of_the_way_stays()
    {
        var town = New();
        var (old, other) = (town.Settler(30, 30), town.Settler(31, 30));
        town.Run(1);
        KnowledgeRules.Change(town.World, 0, known => known.With(new(Piece.Weights, Learning.Full, Way.Trade, 0, null, new([old.Id, other.Id]))));
        Assert.Empty(Memory.AtRisk(town.World));
        town.World.Destroy(other);
        town.Run(100);
        Assert.Equal(old.Id, town.World.All<Notice>().Single(item => item.Component.Kind == NoticeKind.KnowledgeFades).Component.Place);
        town.World.Destroy(old);
        town.Building(BuildingType.Store, 30, 24, 0, (Good.Bread, 80), (Good.Grain, 80));
        town.Building(BuildingType.Well, 36, 24);
        town.Settler(32, 30);
        town.Run(Memory.Lasts - 1_000);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights));
        Assert.True(Has(town, NoticeKind.KnowledgeFades));
        town.Run(2_500);
        Assert.Equal(Learning.Full / 2, Progress(town, Piece.Weights));
        Assert.True(Has(town, NoticeKind.Forgotten));
        Assert.Equal(Refusal.NotKnown, Place(town, BuildingType.Market));
    }

    [Theory]
    [InlineData(BuildingType.School)]
    [InlineData(BuildingType.Market)]
    public void A_school_or_the_building_itself_keeps_what_nobody_knows(BuildingType keeper)
    {
        var town = New();
        town.Settler(30, 30);
        town.Run(1);
        Teach(town, Piece.Weights);
        Assert.Single(Memory.AtRisk(town.World));
        Memory.Keep(town.World, 0);
        Assert.True(KnowledgeRules.Of(town.World)!.Find(Piece.Weights)!.LostAt >= 0);
        town.Building(keeper, 20, 20);
        Assert.Empty(Memory.AtRisk(town.World));
        Memory.Keep(town.World, 0);
        Assert.Equal(-1, KnowledgeRules.Of(town.World)!.Find(Piece.Weights)!.LostAt);
    }

    [Fact]
    public void Grown_children_learn_from_their_parents_and_workers_from_their_trade()
    {
        var town = New();
        var parents = town.Couple(30, 30, 40);
        var (grown, small, worker, stranger) = (town.Child(32, 30, 17, parents), town.Child(33, 30, 6, parents), town.Settler(34, 30), town.Settler(35, 30));
        town.World.Set(worker, Skills.None.After(Skill.Baking, 9_000));
        town.Run(1);
        KnowledgeRules.Change(town.World, 0, known => known.With(new(Piece.DomeOven, Learning.Full, Way.Idea, 0, null, new([parents.Woman.Id]))));
        Memory.PassOn(town.World, 0);
        var holders = KnowledgeRules.Of(town.World)!.Find(Piece.DomeOven)!.Holders.People;
        Assert.Equal([parents.Woman.Id, grown.Id, worker.Id], holders);
        Assert.DoesNotContain(small.Id, holders);
        Assert.DoesNotContain(stranger.Id, holders);
    }

    [Fact]
    public void A_loaded_city_goes_on_to_learn_in_the_same_way()
    {
        var (town, _) = Class();
        town.Run(1_300);
        var loaded = Sim.Saves.SaveFile.Read(Sim.Saves.SaveFile.Write(town.World, new(), []), GameRules.Systems());
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        for (var i = 0; i < 3_000; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        Assert.NotEmpty(KnowledgeRules.Of(loaded)!.Pieces.Items);
    }
}
