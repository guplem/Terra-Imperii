using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// The neighbor decides with what its people saw or heard, and never with the truth that the fog hides.
public sealed class OutlookTests
{
    private const int Ours = Ownership.FirstCity;
    private const int Day = Calendar.TicksPerDay;
    private static readonly Vision Fog = new(IsMapKnown: true, HasFog: true);
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    // On the land of a site of theirs in the far north. Nobody goes there, because they have no goods for the site.
    private static readonly Position FarNorth = SmallTown.At(62, 5);

    private static (SmallTown Town, int City) Two(Vision vision, (Good, int)[]? theirs = null, bool hasMet = true, bool hasHiddenWell = false)
    {
        var (town, city, _, _) = Neighbors.Two(Full, theirs ?? Fed);
        town.Site(BuildingType.Temple, 52, 3).For(town, city);
        var well = town.World.Create(); // In both games, so that all other things have the same numbers.
        if (hasHiddenWell)
        {
            town.World.Set(well, new Building(BuildingType.Well, 38, 104, 0));
        }
        if (hasMet)
        {
            town.Meet(city);
        }
        Sights.Begin(town.World, vision);
        if (hasMet && vision.HasFog)
        {
            KnowEachOther(town, city);
        }
        return (town, city);
    }

    private static void KnowEachOther(SmallTown town, int city)
    {
        town.World.Set(new Entity(city), new SightSystem().Story(town.World, Ours, city));
        town.World.Set(town.World.All<Land>()[0].Entity, new SightSystem().Story(town.World, city, Ours));
        town.Run(SightSystem.Round);
    }

    private static void SomebodyPasses(SmallTown town, int city, Position at)
    {
        var person = town.Puppet(Cell.Of(at).C, Cell.Of(at).R).For(town, city);
        town.Run(2 * SightSystem.Round);
        town.World.Destroy(person);
        town.Run(SightSystem.Round);
    }

    private static bool HasWrong(SmallTown town, int city) => Grievances.Of(town.World, city, Ours).Count > 0;

    [Fact]
    public void A_house_on_their_land_brings_no_complaint_until_somebody_passes()
    {
        var (town, city) = Two(Fog);
        town.Building(BuildingType.Hut, 62, 5);
        town.Run(Day);
        Assert.False(HasWrong(town, city));
        Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.Complain);
        SomebodyPasses(town, city, SmallTown.At(66, 9));
        town.Until(() => HasWrong(town, city), 400);
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 3 * Day);
    }

    // The two games are the same, but one of them has a building of ours that the neighbor cannot see.
    [Theory, Trait("Time", "Long")]
    [InlineData(true)]
    [InlineData(false)]
    public void A_building_that_the_neighbor_cannot_see_changes_nothing_in_its_mind(bool hasFog)
    {
        var games = Enumerable.Range(0, 2).Select(i => Two(hasFog ? Fog : Vision.Absolute, Full, hasHiddenWell: i == 0)).ToArray();
        ulong State(int game)
        {
            var copy = games[game].Town.World.Copy([]);
            foreach (var (well, _) in copy.All<Building>().Where(item => item.Component.Row == 104))
            {
                copy.Destroy(well);
            }
            copy.Remove<SightMap>(copy.All<Land>()[0].Entity); // The building is also an eye of ours.
            return copy.StateHash();
        }

        var isSame = true;
        for (var i = 0; i < 3 * Day && isSame; i++)
        {
            foreach (var (town, _) in games)
            {
                town.Run(1);
                if (i % 700 == 0 && town.World.All<Journey>().FirstOrDefault(item => item.Component is { Host: Ours, Stage: Stage.Wait, Answer: Choice.None }) is { Component: { } journey } waiting)
                {
                    town.Order(new AnswerMessenger(waiting.Entity.Id, journey.Choices[0]));
                }
            }

            // People walk around freely, so one of them can really see it after a day. Then it is no secret any more.
            if (hasFog && i % 200 == 0 && Outlook.Buildings(games[0].Town.World, games[0].City, Ours).Any(item => item.Building.Row == 104))
            {
                Assert.True(i > Day, $"The neighbor saw it after {i} ticks.");
                break;
            }
            isSame = i % 200 != 0 || State(0) == State(1);
        }
        Assert.Equal(hasFog, isSame);
        Assert.Equal(hasFog, games[0].Town.Feels(games[0].City).Talks > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_thirsty_guest_goes_only_to_a_well_that_the_own_city_saw(bool hasFog)
    {
        var (town, city) = Two(hasFog ? Fog : Vision.Absolute, hasHiddenWell: true);
        town.Run(1);
        var hidden = town.World.All<Building>().Single(item => item.Component.Row == 104);
        var springs = new Springs(new Ways());
        var beside = new Cell(hidden.Component.Entrance.C, hidden.Component.Entrance.R + 2);
        Assert.Equal(hidden.Entity, springs.Nearest(town.World, beside, Ours)!.Value.Well);
        Assert.Equal(hasFog, springs.Nearest(town.World, beside, Ours, city)?.Well != hidden.Entity);
    }

    [Fact]
    public void A_wrong_that_is_gone_stays_a_wrong_until_somebody_looks_again()
    {
        var (town, city) = Two(Fog);
        var hut = town.Building(BuildingType.Hut, 62, 5);
        SomebodyPasses(town, city, SmallTown.At(66, 9));
        town.Until(() => HasWrong(town, city), 400);
        town.World.Destroy(hut);
        town.Run(600);
        Assert.Equal(hut.Id, Grievances.Of(town.World, city, Ours).Single().Grievance.Place);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Look), 2 * Day);
        town.Until(() => Grievances.Of(town.World, city, Ours).All(item => item.Grievance.Place == 0), Day);
    }

    [Fact]
    public void Our_carrier_tells_them_that_the_building_is_gone_and_the_present_opens_the_doors()
    {
        var (town, city) = Two(Fog);
        var hut = town.Building(BuildingType.Hut, 62, 5);
        SomebodyPasses(town, city, SmallTown.At(66, 9));
        town.Until(() => HasWrong(town, city), 400);
        town.World.Destroy(hut);
        Relations.Change(town.World, city, Ours, relation => relation with { Stance = Stance.Closed, LastMessage = town.World.Now, Since = town.World.Now });
        Assert.False(Amends.IsBlocked(town.World, city, Ours));
        Outcomes.Delivered(town.World, Ours, new(city, Purpose.BringGift, 0, Stage.Deliver, 0, new(Good.Wood, 2), Load.None));
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
    }

    [Fact]
    public void They_fear_the_homes_that_they_saw_and_not_the_true_number_of_our_people()
    {
        var (town, city) = Two(Fog);
        town.Building(BuildingType.Hut, 16, 62);
        for (var i = 0; i < 9; i++)
        {
            town.Settler(14 + i, 58);
        }
        town.Run(400);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.Larger));
        SomebodyPasses(town, city, SmallTown.At(20, 66));
        town.Run(200);
        // The hut has five beds, and three people live over there.
        Assert.Equal(((500 / 3) - 100) / 3, town.Feels(city).Points(RelationCause.Larger));
    }

    [Fact]
    public void Nobody_offers_a_deal_before_somebody_saw_our_stores_and_the_messenger_names_the_price_there()
    {
        var (town, city) = Two(Fog, [(Good.Wood, 90), (Good.Bread, 60)], hasMet: false);
        town.World.Set(Ownership.All<Stock>(town.World, Ours).First(item => item.Component.Held[Good.Bread] > 0).Entity, new Stock(Amounts.Of((Good.Wood, 60), (Good.Bread, 60), (Good.Stone, 80))));
        KnowEachOther(town, city);
        town.World.Set(new Entity(city), new Character(50, 50, 0));
        Journey? Offer() => NeedOffers.Choose(town.World, city, Ours, town.Feels(city), isUrgent: false);
        Assert.Null(Offer());
        town.Until(() => town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Greet, Stage: Stage.Go }), Day);
        Assert.Equal(Load.None, town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.Greet).Component.Gets);
        town.Until(() => town.Messenger(Purpose.Greet) != 0, Day);
        Assert.True(town.World.Get<Journey>(new(town.Messenger(Purpose.Greet))).Gets.Amount > 0);
        Assert.Null(StoreNews.Last(town.World, city, Ours));
        town.Answer(Purpose.Greet, Choice.Welcome);
        Assert.Equal(60, StoreNews.Last(town.World, city, Ours)!.Held[Good.Wood]);
        Assert.NotNull(Offer());
    }

    [Fact]
    public void A_neighbor_that_never_met_us_sends_people_to_find_us_and_then_a_messenger()
    {
        var (town, city) = Two(Fog, hasMet: false);
        Assert.False(Sights.Knows(town.World, city, Ours));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Look), 300);
        Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.Greet);
        town.Until(() => town.Messenger(Purpose.Greet) != 0, 2 * Day);
        Assert.Contains(Sights.Buildings(town.World, city), building => building.Told == Teller.Scout);
    }

    [Fact]
    public void Trees_that_somebody_cuts_with_no_witness_bring_no_anger()
    {
        var (town, city) = Two(Fog);
        Grievances.CutTree(town.World, city, Ours, FarNorth);
        Assert.False(HasWrong(town, city));
        Grievances.CutTree(town.World, city, Ours, SmallTown.At(84, 58));
        Assert.True(HasWrong(town, city));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_blow_far_away_is_known_only_when_a_traveller_comes_home(bool comesHome)
    {
        var (town, city) = Two(Fog);
        var person = Ownership.All<Citizen>(town.World, city)[0].Entity;
        town.World.Set(person, FarNorth);
        town.World.Set(person, new Journey(Ours, Purpose.Visit, 0, Stage.Go, town.World.Now, Load.None, Load.None));
        town.Run(2 * SightSystem.Round);
        Incidents.Report(town.World, city, Ours, town.World.Get<Position>(person), false);
        Assert.False(HasWrong(town, city));
        if (!comesHome)
        {
            town.World.Destroy(person);
            town.Run(400);
            Assert.False(HasWrong(town, city));
            return;
        }
        town.World.Set(person, SmallTown.At(88, 58));
        town.Run(2 * SightSystem.Round);
        Assert.Equal(GrievanceCause.Violence, Grievances.Of(town.World, city, Ours).Single().Grievance.Cause);
    }

    [Fact]
    public void The_first_teller_of_a_building_stays_the_reason()
    {
        var (town, city) = Two(Fog);
        var quarry = town.Building(BuildingType.Quarry, 62, 5);
        var trader = Ownership.All<Citizen>(town.World, city)[0].Entity;
        town.World.Set(trader, SmallTown.At(66, 9));
        town.World.Set(trader, new Journey(Ours, Purpose.Trade, 0, Stage.Return, town.World.Now, Load.None, Load.None));
        town.Run(2 * SightSystem.Round);
        town.World.Remove<Journey>(trader);
        town.World.Set(trader, SmallTown.At(88, 58));
        town.Run(2 * SightSystem.Round);
        Assert.Equal(Teller.Trader, Sights.Buildings(town.World, city).Single(item => item.Id == quarry.Id).Told);
        SomebodyPasses(town, city, SmallTown.At(66, 9));
        Assert.Equal(Teller.Trader, Sights.Buildings(town.World, city).Single(item => item.Id == quarry.Id).Told);
    }

    [Fact]
    public void A_plan_ignores_a_hidden_building_and_the_order_does_not()
    {
        var (town, city) = Two(Fog);
        town.Building(BuildingType.Well, 66, 20);
        var place = new Building(BuildingType.Hut, 65, 19, 0);
        Assert.Equal(Refusal.None, Placement.Check(town.World, place, city, asKnown: true));
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(town.World, place, city));
        SomebodyPasses(town, city, SmallTown.At(66, 26));
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(town.World, place, city, asKnown: true));
    }

    [Fact]
    public void A_waiting_payment_sends_a_carrier_to_look_and_an_empty_store_is_no_broken_promise()
    {
        var (town, city) = Two(Fog, Full);
        var deal = town.World.Create();
        town.World.Set(deal, new Agreement(city, Ours, new(Good.Bread, 3), new(Good.Stone, 2), 3, 0, 90 * Day));
        var trust = town.Feels(city).Trust;
        town.Until(() => town.Messenger(Purpose.Trade) != 0 || town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Trade, Stage: Stage.Return }), 2 * Day);
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.Trade), Day);
        Assert.Equal(0, town.World.Get<Agreement>(deal).Missed);
        Assert.True(town.Feels(city).Trust >= trust);
        Assert.DoesNotContain(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeMissed);
    }

    // A larger house took the place of the hut. Our carrier says that the hut is gone, and what stands there now.
    [Fact]
    public void A_new_building_in_the_place_of_the_old_one_keeps_the_doors_closed()
    {
        var (town, city) = Two(Fog);
        var hut = town.Building(BuildingType.Hut, 62, 5);
        SomebodyPasses(town, city, SmallTown.At(66, 9));
        town.Until(() => HasWrong(town, city), 400);
        town.World.Destroy(hut);
        var house = town.Building(BuildingType.BrickHouse, 62, 5);
        Relations.Change(town.World, city, Ours, relation => relation with { Stance = Stance.Closed, LastMessage = town.World.Now, Since = town.World.Now });
        Outcomes.Delivered(town.World, Ours, new(city, Purpose.BringGift, 0, Stage.Deliver, 0, new(Good.Wood, 2), Load.None));
        Assert.Equal(Stance.Closed, town.Feels(city).Stance);
        town.Run(400);
        Assert.Equal(house.Id, Grievances.Of(town.World, city, Ours).Single().Grievance.Place);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.LandReturned));
    }

    [Fact]
    public void A_plan_ignores_goods_of_others_that_nobody_sees()
    {
        var (town, city) = Two(Fog);
        Entity Pile(int c, int r)
        {
            var pile = town.World.Create();
            town.World.Set(pile, SmallTown.At(c, r));
            town.World.Set(pile, new Pile(Good.Wood, 3, 0));
            return pile;
        }
        Pile(66, 20);
        var place = new Building(BuildingType.Hut, 65, 19, 0);
        var farm = new Building(BuildingType.Farm, 65, 24, 0);
        Refusal Hut(bool asKnown) => Placement.Check(town.World, place, city, asKnown: asKnown);
        Assert.Equal((Refusal.None, Refusal.GoodsInTheWay), (Hut(true), Hut(false)));
        var field = Farms.Suggest(town.World, farm, 90, city: city, asKnown: true);
        Assert.Equal(Refusal.None, Farms.Check(town.World, farm, field, city, true));
        var hidden = field.First(cell => !farm.Covers(cell) && cell != farm.Entrance);
        Pile(hidden.C, hidden.R);
        Assert.Contains(hidden, Farms.Suggest(town.World, farm, 90, city: city, asKnown: true));
        Assert.Equal((Refusal.None, Refusal.GoodsInTheWay), (Farms.Check(town.World, farm, field, city, true), Farms.Check(town.World, farm, field, city)));
        Pile(66, 21).For(town, city);
        Assert.Equal(Refusal.GoodsInTheWay, Hut(true));
    }

    // The work ends after the last look of the neighbor and before its next thought.
    [Fact]
    public void A_kept_promise_is_not_broken_when_the_building_is_just_gone()
    {
        var (town, city) = Two(Fog);
        var hut = town.Building(BuildingType.Hut, 62, 5);
        town.Puppet(66, 9).For(town, city);
        town.Until(() => HasWrong(town, city), 400);
        var (entity, wrong) = Grievances.Of(town.World, city, Ours).Single();
        town.World.Set(entity, wrong with { Talks = Talks.Promised, IsBuilt = true, Since = town.World.Now });
        town.World.Destroy(hut);
        new LandWatch().Look(town.World, city, Ours, false);
        town.Run(400);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.BrokenPromise));
        Assert.True(town.Feels(city).Points(RelationCause.LandReturned) > 0);
    }
}
