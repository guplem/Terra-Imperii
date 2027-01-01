using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// A messenger comes in the morning and is home before dark.
public sealed class DayTripTests
{
    private const int Day = Calendar.TicksPerDay;
    private const int Minute = 60 * World.TicksPerSecond;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];

    // The distance of the usual neighbor on a small land, on a large one and on a very large one. From farther away, nobody is home in the light.
    [Theory]
    [InlineData(115, true)]
    [InlineData(200, true)]
    [InlineData(240, true)]
    [InlineData(300, true)]
    [InlineData(350, false)]
    [InlineData(380, false)]
    [InlineData(390, false)]
    [InlineData(600, false)]
    public void A_guest_sleeps_first_comes_in_the_light_waits_four_minutes_and_is_home_healthy(int apart, bool isLight)
    {
        var (town, city) = Far(apart);
        town.Until(() => town.World.All<Journey>().Count > 0, 3 * Day);
        var left = Clock.TimeOfDay(town.World.Now);
        Assert.True(apart is 300 or 600 || left is < Clock.NightStart or >= Day - (Day / 6), $"{left}");
        town.Until(() => town.Messenger(Purpose.Greet) != 0, Day);
        var person = new Entity(town.Messenger(Purpose.Greet));
        var came = town.World.Now;
        Assert.False(Clock.IsNight(came));
        Assert.True(apart == 600 || town.NeedsOf(person).Sleep > 200, $"{town.NeedsOf(person)}");
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Return, Day);
        Assert.True(town.World.Now - came >= 4 * Minute, $"{town.World.Now - came}");
        Assert.False(Clock.IsNight(town.World.Now));
        town.Until(() => !town.World.Has<Journey>(person), Day);
        // From 600 cells, this is the light of the next morning.
        Assert.Equal(isLight, !Clock.IsNight(town.World.Now) && town.World.Now / Day == came / Day);
        Assert.True(town.NeedsOf(person).Health >= (apart == 600 ? 900 : 950), $"left {left}, came {came}, home {town.World.Now}: {town.NeedsOf(person)}");
        Assert.Equal((0, 1), (town.Feels(city).Trust, town.Feels(city).Ignored));
    }

    [Theory]
    [InlineData(Purpose.Propose, false)]
    [InlineData(Purpose.BringGift, false)]
    [InlineData(Purpose.Settle, false)]
    [InlineData(Purpose.Greet, true)]
    public void A_start_is_possible_on_each_distance_and_never_before_dusk(Purpose purpose, bool isPlayer)
    {
        for (var apart = 20; apart < 1_000; apart += 20)
        {
            var (first, last) = DayTrip.Hours(apart, purpose, isPlayer, false);
            Assert.True(first <= 0 && first >= Clock.NightStart - Day && last >= first + 200, $"{apart}: {first} to {last}");
        }
    }

    [Fact]
    public void A_late_answer_with_goods_still_leaves_light_for_the_slow_way_home()
    {
        var (town, city, _, _) = Neighbors.Two(Full, [(Good.Bread, 60)]);
        town.Meet(city);
        Assert.True(Envoys.Send(town.World, city, new(Ownership.FirstCity, Purpose.AskForFood, 0, Stage.Go, town.World.Now, Load.None, new(Good.Bread, 20))));
        town.Until(() => town.Messenger(Purpose.AskForFood) != 0, Day);
        var person = new Entity(town.Messenger(Purpose.AskForFood));
        town.Until(() => town.World.Now >= town.World.Get<Journey>(person).Until - 5, Day);
        Assert.False(Clock.IsNight(town.World.Now));
        town.Order(new AnswerMessenger(person.Id, Choice.GiveGift));
        town.Until(() => town.World.Get<Hands>(person).Holds(Good.Bread) > 0, Minute);
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.False(Clock.IsNight(town.World.Now));
        Assert.True(town.Feels(city).Trust > 0);
    }

    [Fact]
    public void Silence_costs_trust_only_after_a_warning()
    {
        foreach (var (purpose, points) in ((Purpose, int)[])[(Purpose.AskForFood, 0), (Purpose.OfferPeace, 0), (Purpose.Warn, -2)])
        {
            var (town, city, _, _) = Neighbors.Two(Full, [(Good.Bread, 60)]);
            town.Meet(city);
            Outcomes.Home(town.World, city, town.World.All<Needs>()[^1].Entity, new(0, purpose, 0, Stage.Return, 0, Load.None, Load.None, Until: 1));
            Assert.Equal((points, points == 0 ? 1 : 0), (town.Feels(city).Trust, town.Feels(city).Ignored));
        }
    }

    [Fact]
    public void Our_messenger_turns_round_when_the_way_closes_and_the_player_reads_it()
    {
        // A ridge with one pass, and somebody builds in it.
        var town = new DealTown(height: (c, r) => c is > 48 and < 54 && (r < 48 || r > 51) ? 60_000 : 5_000);
        var (person, deal) = Sent(town);
        town.Run(100);
        Assert.Equal(Stage.Go, town.World.Get<Journey>(person).Stage);
        town.Town.Building(BuildingType.Store, 48, 46);
        Assert.True(town.World.Get<Position>(person).X < 48 * Land.CellSize);
        town.Until(() => town.World.TryGet<Journey>(person, out var journey) && journey.Stage == Stage.Return, Day);
        Assert.Equal(town.City, town.World.All<Notice>().Select(item => item.Component).Single(notice => notice.Kind == NoticeKind.NoWayThere).City);
        town.Until(() => !town.World.Has<Journey>(person), Minute * 2);
        Assert.Equal((DealState.Refused, Objection.NoWay), (town.World.Get<Deal>(deal).State, town.World.Get<Deal>(deal).Why));
        Assert.Equal(0, town.Feels.Ignored);
    }

    [Fact]
    public void When_the_way_home_closes_the_player_reads_it_at_once_and_the_guest_drinks_and_eats_until_it_is_open()
    {
        var town = new DealTown(height: (c, r) => c is > 48 and < 54 && (r < 48 || r > 51) ? 60_000 : 5_000);
        var (person, _) = Sent(town);
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Return, Day);
        var wall = town.Town.Building(BuildingType.Store, 48, 46);
        bool IsTold() => town.World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.NoWayHome && item.Component.City == town.City);
        town.Town.Until(IsTold, Minute);
        town.Town.Run(3 * Day);
        Assert.True(town.Town.NeedsOf(person) is { Health: >= 950, Water: > 200, Food: > 200 }, $"{town.Town.NeedsOf(person)}");
        Assert.Single(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.NoWayHome);
        town.World.Destroy(wall);
        town.Town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.False(IsTold());
    }

    [Fact]
    public void Before_the_sunrise_a_city_already_thinks_of_the_wood_of_that_day()
    {
        var town = new DealTown(ours: [], theirs: []);
        town.Town.Building(BuildingType.Hut, 88, 62).For(town.Town, town.City);
        Move(town, (7 * Day) - 400);
        var stores = StoreNews.Look(town.World, town.City, town.City);
        Assert.True(NeedOffers.IsCold(town.World, stores));
        Move(town, (7 * Day) - Clock.NightStart);
        Assert.False(NeedOffers.IsCold(town.World, stores));
    }

    [Fact]
    public void An_own_offer_of_the_last_autumn_day_does_not_come_in_spring()
    {
        var town = new DealTown();
        Move(town, (9 * Day) - Clock.NightStart + 2_000);
        var offer = town.World.Create();
        town.World.Set(offer, new OwnOffer(town.City, 0, new([DealPart.Goods(Good.Stone, 1)]), new([DealPart.Goods(Good.Wood, 1)]), town.World.Now));
        town.Run(DealSystem.Interval + 1);
        Assert.False(town.World.Has<OwnOffer>(offer));
        Assert.Empty(town.World.All<Journey>());
    }

    [Fact]
    public void When_the_other_city_dies_out_the_player_reads_why_the_deal_is_over()
    {
        var town = new DealTown();
        var (_, deal) = Sent(town);
        foreach (var (person, _) in Ownership.All<Needs>(town.World, town.City))
        {
            town.World.Destroy(person);
        }
        town.Run(DealSystem.Interval + 1);
        Assert.False(town.World.Has<Deal>(deal));
        Assert.Equal(town.City, town.World.All<Notice>().Single(item => item.Component.Kind == NoticeKind.NobodyThere).Component.City);
    }

    [Fact]
    public void A_warning_that_never_arrived_is_no_refusal()
    {
        var town = new DealTown();
        var wrong = town.World.Create();
        town.World.Set(wrong, new Grievance(town.City, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 60), 30, Talks.Refused, 0));
        Outcomes.Home(town.World, town.City, town.World.All<Needs>()[^1].Entity, new(0, Purpose.WarnOfTrees, wrong.Id, Stage.Return, 0, Load.None, Load.None));
        Assert.Equal((Stance.Open, Talks.Refused), (town.Feels.Stance, town.World.Get<Grievance>(wrong).Talks));
    }

    [Fact]
    public void An_order_of_the_afternoon_leaves_on_the_next_morning()
    {
        var town = new DealTown();
        town.Run(Clock.NightStart - 300);
        Assert.Equal(Departure.Morning, DealRules.Leaves(town.World, 0, town.City, Purpose.Propose));
        var (person, _) = Sent(town);
        Assert.InRange(town.World.Now, Day - 1_500, Day + 3_000);
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.False(Clock.IsNight(town.World.Now));
    }

    [Fact]
    public void Nobody_leaves_in_the_last_evening_of_autumn_for_a_winter_morning()
    {
        var town = new DealTown();
        town.Town.WaitUntil((3 * Calendar.TicksPerSeason) - 200);
        Assert.Equal(Departure.Spring, DealRules.Leaves(town.World, 0, town.City, Purpose.Propose));
    }

    [Fact]
    public void Two_cities_with_a_word_on_the_same_morning_both_come()
    {
        var (town, veii, _, _) = Neighbors.Two(Full, [(Good.Bread, 60)]);
        var caere = town.City(55, 15, "Caere");
        town.Building(BuildingType.Store, 53, 10, 0, (Good.Bread, 60)).For(town, caere);
        town.Building(BuildingType.Well, 59, 10).For(town, caere);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(53 + i, 18).For(town, caere);
        }
        foreach (var city in (int[])[veii, caere])
        {
            town.Meet(city);
            town.World.Set(town.World.Create(), new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 40), 60, Talks.None, -3 * Day));
        }
        HashSet<int> came = [];
        town.Until(() =>
        {
            came.UnionWith(NeighborProblems.Messengers(town.World).Select(notice => notice.City));
            return came.Count == 2;
        }, 2 * Day);
    }

    [Fact]
    public void A_guest_of_an_old_save_who_waits_goes_home_too()
    {
        var (town, _, _, _) = Neighbors.Two(Full, [(Good.Bread, 60)]);
        town.Until(() => town.Messenger(Purpose.Greet) != 0, 3 * Day);
        var person = new Entity(town.Messenger(Purpose.Greet));
        // So the step of the saves leaves it.
        town.World.Set(person, town.World.Get<Journey>(person) with { Until = 0 });
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.False(Clock.IsNight(town.World.Now));
    }

    private static void Move(DealTown town, long tick) => typeof(World).GetProperty(nameof(World.Now))!.SetValue(town.World, tick);

    // Our order waits until somebody takes it.
    private static (Entity Person, Entity Deal) Sent(DealTown town)
    {
        town.Town.Order(new ProposeDeal(town.City, new([DealPart.Goods(Good.Wood, 1)]), new([DealPart.Goods(Good.Stone, 1)])));
        town.Until(() => Ownership.All<Journey>(town.World, 0).Any(item => item.Component.Purpose == Purpose.Propose), Day + (Day / 2));
        var (person, journey) = Ownership.All<Journey>(town.World, 0).First(item => item.Component.Purpose == Purpose.Propose);
        return (person, new(journey.Subject));
    }

    // Two cities on open grass, so many cells from each other.
    private static (SmallTown Town, int City) Far(int apart)
    {
        // The land starts in its middle, and there is our city for the rules.
        var size = (2 * apart) + 80;
        var (c, r) = (size / 2, size / 2);
        var town = new SmallTown(size, (_, _) => Ground.Grass);
        var city = town.City(c + apart, r);
        foreach (var (at, owner) in ((int, int)[])[(c, Ownership.FirstCity), (c + apart, city)])
        {
            Entity[] all =
            [
                town.Building(BuildingType.Store, at - 2, r - 5, 0, Full), town.Building(BuildingType.Square, at - 10, r - 5), town.Building(BuildingType.Well, at + 4, r - 5),
                town.Building(BuildingType.Hut, at - 2, r + 7), town.Settler(at, r + 3), town.Settler(at + 1, r + 3), town.Settler(at + 2, r + 3),
            ];
            Array.ForEach(all, thing => thing.For(town, owner));
        }
        return (town, city);
    }
}
