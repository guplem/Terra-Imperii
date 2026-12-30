using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

/// <summary>Each people learns other things, and learns them in another way.</summary>
public sealed class BookTests
{
    private static readonly Design Villa = new(BuildingType.BrickHouse, Civilization.Egypt);

    public static TheoryData<Civilization> All => [.. Enum.GetValues<Civilization>(), MaizePeople.Civilization, MaizePeople.GrainEaters, SharingPeople.Civilization];

    // What a city can know in the end, when these are all the ways to learn.
    private static HashSet<Piece> Reach(IReadOnlyList<BookRow> rows)
    {
        HashSet<Piece> known = [];
        while (rows.FirstOrDefault(row => !known.Contains(row.Piece) && row.Needs.All(known.Contains)) is { } next)
        {
            known.Add(next.Piece);
        }
        return known;
    }

    private static (SmallTown Town, int City) Partners(Civilization ours, Civilization theirs, params (Good, int)[] goods)
    {
        var (town, city, _, _) = Neighbors.Two(goods, []);
        Culture.Settle(town.World, ours);
        Culture.Settle(town.World, theirs, city);
        town.KnowsAll(city);
        town.Run(1);
        return (town, city);
    }

    private static void TradeFor(SmallTown town, int city, int loads)
    {
        for (var load = 0; load < loads; load++)
        {
            Discovery.Trade(town.World, Ownership.FirstCity, city);
        }
    }

    private static void Teach(SmallTown town, Piece piece) => KnowledgeRules.Change(town.World, Ownership.FirstCity, known =>
        known.With(new(piece, Learning.Full, Way.Trade, town.World.Now, null, Holders.None)));

    [Fact]
    public void The_table_has_each_piece_once_and_each_piece_gives_something()
    {
        Assert.Equal(Enum.GetValues<Piece>().Where(piece => piece != Piece.None), PieceKinds.All.Select(kind => kind.Piece));
        Assert.All(PieceKinds.All, kind =>
        {
            Assert.Same(kind, PieceKinds.Of(kind.Piece));
            Assert.True(kind.Opens.Count > 0 || kind.Gain != Gain.None, $"{kind.Piece}");
            Assert.Contains(Enum.GetValues<Civilization>(), people => PeopleKinds.Of(people).Row(kind.Piece) is not null);
            foreach (var design in kind.Opens.Where(design => design.People is not null))
            {
                // Its own people builds it and learns it, and the player can place it with one click.
                var people = design.People!.Value;
                Assert.True(PeopleKinds.Of(people).Builds(design.Type) && PeopleKinds.Of(people).Row(kind.Piece) is not null, $"{kind.Piece}");
                Assert.False(design.Type is BuildingType.Farm or BuildingType.Road, $"{kind.Piece}");
            }
        });
        // Who learns the temple from another people needs its blocks too, so the large quarry comes with both.
        var twice = PieceKinds.All.SelectMany(kind => kind.Opens.Select(design => (kind.Piece, design))).GroupBy(item => item.design).Where(group => group.Count() > 1).SelectMany(group => group);
        Assert.Equal([(Piece.Wedges, new Design(BuildingType.BlockQuarry, Civilization.Rome)), (Piece.Arch, new(BuildingType.BlockQuarry, Civilization.Rome))], twice);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void No_piece_of_a_book_is_impossible_to_reach_or_useless(Civilization civilization)
    {
        // This adds the peoples of the tests to the table, also when this test runs alone.
        Assert.All((PeopleKind[])[MaizePeople.Kind, SharingPeople.Kind], Assert.NotNull);
        var book = PeopleKinds.Of(civilization).Book;
        Assert.NotEmpty(book);

        // An old city has no neighbor, so a school must be enough.
        Assert.Equal(book.Select(row => row.Piece).Order(), Reach(book).Order());
        Assert.All(book, row =>
        {
            Assert.True(row.Lessons > 0, $"{row.Piece}");
            Assert.Equal(row.Practice > 0, row.Skill != Skill.None);
            Assert.True(Books.Helps(civilization, row.Piece), $"{row.Piece} gives nothing to {civilization}.");
            Assert.True(
                row.Kind.Gain == Gain.None || Gains.Shown(row.Kind.Gain, 100 + row.Kind.Percent, civilization) > Gains.Shown(row.Kind.Gain, 100, civilization),
                $"The numbers of {row.Piece} are equal.");
        });
    }

    [Fact]
    public void Each_people_can_get_each_piece_of_the_others_by_trade()
    {
        foreach (var ours in Enum.GetValues<Civilization>())
        {
            foreach (var theirs in Enum.GetValues<Civilization>().Where(theirs => theirs != ours))
            {
                var foreign = PeopleKinds.Of(theirs).Book.Where(row => PeopleKinds.Of(ours).Row(row.Piece) is null).Select(row => Books.Row(ours, row.Piece)).ToArray();
                Assert.NotEmpty(foreign);
                Assert.All(foreign, row => Assert.True(row.TradeDays > 0, $"{theirs} never speaks about {row.Piece}, and {ours} cannot find it."));
                Assert.Equal([], foreign.Select(row => row.Piece).Except(Reach([.. PeopleKinds.Of(ours).Book, .. foreign])));
            }
        }
    }

    [Fact]
    public void The_city_buildings_of_each_people_wait_for_a_piece_of_its_own_book()
    {
        foreach (var civilization in Enum.GetValues<Civilization>())
        {
            Assert.All(
                PeopleKinds.Of(civilization).Buildings.Where(type => type is BuildingType.BrickHouse or BuildingType.Temple or BuildingType.Market),
                type => Assert.NotNull(PeopleKinds.Of(civilization).Row(Books.Openers(civilization, type, civilization)[0].Piece)));
        }
    }

    [Fact]
    public void Two_peoples_pay_different_prices_for_one_piece()
    {
        var (roman, egyptian) = (Books.Row(Civilization.Rome, Piece.Writing), Books.Row(Civilization.Egypt, Piece.Writing));
        Assert.NotEqual(roman.Lessons, egyptian.Lessons);
        foreach (var row in new[] { roman, egyptian })
        {
            var town = new SmallTown();
            Culture.Settle(town.World, row == roman ? Civilization.Rome : Civilization.Egypt);
            var school = town.Building(BuildingType.School, 30, 34, 2);
            var teacher = town.Settler(30, 30);
            town.Run(1);
            Assert.Equal(Refusal.None, KnowledgeRules.Choose(town.World, Ownership.FirstCity, Piece.Writing));
            Assert.Same(row, Schools.Subject(town.World, Ownership.FirstCity));
            Schools.EndLesson(town.World, school, teacher);
            Assert.Equal(Discovery.Share(row.Lessons), KnowledgeRules.Of(town.World)!.Find(Piece.Writing)!.Progress);
        }
    }

    [Fact]
    public void Nobody_finds_a_piece_alone_that_is_not_in_the_own_book()
    {
        var town = new SmallTown();
        var mason = town.Settler(30, 30);
        town.Run(1);
        Teach(town, Piece.Shaduf);
        Assert.NotEqual(Refusal.None, KnowledgeRules.Choose(town.World, Ownership.FirstCity, Piece.WalledGarden));
        Discovery.Practice(town.World, mason, Skill.Building, 100_000);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Mortar));
        Assert.Null(KnowledgeRules.Of(town.World)!.Find(Piece.WalledGarden));
    }

    [Fact]
    public void A_Roman_city_learns_the_villa_from_Egypt_and_builds_it_as_in_Egypt()
    {
        var (town, city) = Partners(Civilization.Rome, Civilization.Egypt, (Good.Wood, 60), (Good.Stone, 60), (Good.Bread, 80));
        Assert.True(KnowledgeRules.Knows(town.World, Piece.WalledGarden, city));
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, Villa, Ownership.FirstCity));
        town.Order(new PlaceBuilding(BuildingType.BrickHouse, 30, 20, 0, Civilization.Egypt));
        town.Run(1);
        Assert.Equal(Refusal.NotKnown, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);

        // Everything that Egypt tells, one piece after the other.
        TradeFor(town, city, PeopleKinds.Of(Civilization.Egypt).Book.Sum(row => Books.Row(Civilization.Rome, row.Piece).TradeLoads));
        Assert.Equal(Way.Trade, KnowledgeRules.Of(town.World)!.Find(Piece.WalledGarden)!.By);
        town.Order(new PlaceBuilding(BuildingType.BrickHouse, 30, 20, 0, Civilization.Egypt));
        town.Run(1);
        var villa = Assert.Single(Ownership.All<Site>(town.World, Ownership.FirstCity)).Entity;
        Assert.Same(PeopleKinds.Of(Civilization.Egypt).Of(BuildingType.BrickHouse), town.World.Get<Building>(villa).Kind);

        town.Until(() => Storage.IsReady(town.World, villa), 6 * Calendar.TicksPerDay);
        Assert.Equal(Civilization.Egypt, town.World.Get<Building>(villa).Builders);
        var mark = CityHistory.Of(town.World)!.Marks.Items.Single(item => item.Type == BuildingType.BrickHouse);
        Assert.Equal(Civilization.Egypt, mark.Builders);

        // The city learned one more way to build a house, and no Roman piece came with it.
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity));
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Bricks));
    }

    [Theory]
    [InlineData(Piece.Bricks)]
    [InlineData(Piece.WalledGarden)]
    public void A_people_that_shares_a_piece_opens_its_own_building_with_it_and_one_piece_is_enough(Piece piece)
    {
        Assert.NotNull(SharingPeople.Kind);
        var town = new SmallTown();
        Culture.Settle(town.World, SharingPeople.Civilization);
        town.Run(1);
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity));
        Teach(town, piece);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity));

        // It found the piece alone, so it does not build as the inventors do.
        Assert.All(Enum.GetValues<Civilization>(), other => Assert.Equal(
            Refusal.NotOfThisPeople, KnowledgeRules.Check(town.World, new(BuildingType.BrickHouse, other), Ownership.FirstCity)));
        Construction.Found(town.World, Culture.Plan(town.World, BuildingType.BrickHouse, 20, 20, 0), true);
        town.Settler(30, 30);
        Assert.Empty(Memory.AtRisk(town.World));
    }

    [Fact]
    public void The_question_who_builds_what_takes_no_memory()
    {
        var town = new SmallTown();
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity));
        Assert.Equal(Refusal.NotOfThisPeople, KnowledgeRules.Check(town.World, new(BuildingType.BrickHouse, Civilization.Egypt), Ownership.FirstCity));
        town.Run(1);
        KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var answer = KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(Refusal.NotKnown, answer);
    }

    [Fact]
    public void An_old_wish_for_a_piece_of_others_does_not_reach_the_school()
    {
        var town = new SmallTown();
        Culture.Settle(town.World, Civilization.Egypt);
        town.Run(1);
        KnowledgeRules.Change(town.World, Ownership.FirstCity, known => known with { Study = Piece.Bricks });
        Assert.NotNull(PeopleKinds.Of(Civilization.Egypt).Row(Schools.Subject(town.World, Ownership.FirstCity)!.Piece));
    }

    [Fact]
    public void An_own_house_can_become_one_of_another_people()
    {
        var town = new SmallTown();
        var house = town.Building(BuildingType.BrickHouse, 30, 30);
        town.Building(BuildingType.Store, 44, 30, 0, (Good.Wood, 80), (Good.Stone, 80), (Good.Clay, 80), (Good.Straw, 80));
        town.Run(1);
        Teach(town, Piece.WalledGarden);
        Assert.Equal(Refusal.WrongPlace, Demolishing.CheckReplace(town.World, house, BuildingType.BrickHouse));
        Assert.Equal(Refusal.WrongPlace, Demolishing.CheckReplace(town.World, house, new(BuildingType.BrickHouse, Civilization.Rome)));
        town.Order(new Replace(house.Id, BuildingType.BrickHouse, Civilization.Egypt));
        town.Run(1);
        Assert.Equal(Civilization.Egypt, town.World.Get<Demolition>(house).Next!.Builders);
    }

    // The villa stands, but nobody knows it any more. A brick house next to it would not help.
    [Fact]
    public void Only_a_building_of_the_same_people_keeps_its_piece()
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Building(BuildingType.BrickHouse, 20, 20);
        town.Run(1);
        Teach(town, Piece.WalledGarden);
        Assert.Contains(Memory.AtRisk(town.World), item => item.Piece.Piece == Piece.WalledGarden);
        Construction.Found(town.World, Culture.Plan(town.World, Villa, 40, 40, 0), true);
        Assert.DoesNotContain(Memory.AtRisk(town.World), item => item.Piece.Piece == Piece.WalledGarden);
    }

    [Fact]
    public void A_city_with_a_building_of_others_knows_its_piece_from_the_start()
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        Construction.Found(town.World, Culture.Plan(town.World, Villa, 40, 40, 0), true);
        var world = town.World.Copy(GameRules.Systems());
        world.Tick();
        Assert.Equal([Piece.Shaduf, Piece.WalledGarden], KnowledgeRules.Of(world)!.Pieces.Items.Select(item => item.Piece));
    }

    // People with no market have no use for fair weights, and people with no mill none for millstones.
    [Fact]
    public void A_trade_never_teaches_what_gives_nothing()
    {
        Assert.False(Books.Helps(MaizePeople.Civilization, Piece.Millstones));
        Assert.True(Books.Helps(MaizePeople.Civilization, Piece.Weights));
        Assert.False(Books.Helps(MaizePeople.GrainEaters, Piece.Weights));

        // With no school, writing gives them nothing itself. But the healers write their herbs down.
        Assert.False(Gains.IsFor(PieceKinds.Of(Piece.Writing), MaizePeople.GrainEaters));
        Assert.True(Books.Helps(MaizePeople.GrainEaters, Piece.Writing));
        var (town, city) = Partners(MaizePeople.Civilization, Civilization.Rome);
        TradeFor(town, city, 100);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Millstones));
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Bricks));
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, new(BuildingType.BrickHouse, Civilization.Rome), Ownership.FirstCity));
        Assert.Equal(Refusal.NotOfThisPeople, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Ownership.FirstCity));
    }
}
