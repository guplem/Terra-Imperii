using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Deposits;

// Two cities that want the stone of the same place.
public sealed class RivalTests
{
    private const int Day = Calendar.TicksPerDay;

    // Ours is in the west and theirs in the east. Zone 1 is in the middle, and zone 2 lies behind their city.
    private static (SmallTown Town, int City) Two(int middle, int behind)
    {
        (int Zone, int Rich) Zone(int c, int r) => r is < 20 or > 40 ? (0, 0) : c is >= 45 and < 60 ? (1, 60) : c >= 104 ? (2, 90) : (0, 0);
        var town = new SmallTown(130, (c, r) => Zone(c, r).Zone > 0 ? Ground.Stone : Ground.Grass, zones: Zone);
        var city = town.City(90, 55);
        town.Deposit(1, middle, heart: SmallTown.At(52, 30));
        if (behind > 0)
        {
            town.Deposit(2, behind, heart: SmallTown.At(116, 30));
        }
        town.Building(BuildingType.Store, 14, 50, 0, (Good.Stone, 60), (Good.Bread, 60), (Good.Wood, 60), (Good.StonePick, 9));
        town.Building(BuildingType.Store, 88, 50, 0, (Good.Wood, 40), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 70)).For(town, city);
        town.Building(BuildingType.Well, 20, 50);
        town.Building(BuildingType.Well, 94, 50).For(town, city);
        for (var i = 0; i < 4; i++)
        {
            town.Settler(14 + i, 58);
            town.Settler(88 + i, 58).For(town, city);
        }
        for (var i = 0; i < 30; i++)
        {
            town.Tree(80 + (i % 6 * 2), 70 + (i / 6 * 2));
        }
        town.Meet(city);

        // It thinks often and forgets nothing, so the tests are short.
        town.World.Set(new Entity(city), new Leadership(RivalSkill.VeryHard));
        return (town, city);
    }

    private static Building? Theirs(SmallTown town, int city) =>
        Ownership.All<Building>(town.World, city).Where(item => item.Component.Type == BuildingType.Quarry).Select(item => item.Component).LastOrDefault();

    private static int ZoneOf(SmallTown town, Building building) => Digging.Under(town.World, building)!.Value.Deposit.Zone;

    [Fact]
    public void The_mayor_takes_the_rich_zone_and_not_the_one_where_we_dig()
    {
        var (town, city) = Two(1_000, 1_000);
        town.Building(BuildingType.Quarry, 48, 28);
        town.Until(() => Theirs(town, city) != null, 2 * Day);
        Assert.Equal(2, ZoneOf(town, Theirs(town, city)!));
    }

    [Fact]
    public void The_mayor_sees_the_end_of_its_stone_and_opens_the_next_place_before_it()
    {
        var (town, city) = Two(1_000, 1_000);
        var old = town.Building(BuildingType.Quarry, 108, 24).For(town, city);
        var (entity, zone) = town.World.All<Deposit>().Single(item => item.Component.Zone == 2);
        town.World.Set(entity, zone with { Left = 150 });
        town.Until(() => ZoneOf(town, Theirs(town, city)!) == 1, 2 * Day);
        Assert.True(town.World.Get<Deposit>(entity).Left > 0);

        // Nothing is left there, so the old quarry makes room.
        town.World.Set(entity, zone with { Left = 0 });
        town.Until(() => !town.World.Has<Building>(old), 3 * Day);
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(Choice.Accept)]
    [InlineData(Choice.GiveGift)]
    [InlineData(Choice.Refuse)]
    public void A_neighbor_with_no_stone_asks_before_it_digs_where_we_dig(Choice answer)
    {
        var (town, city) = Two(1_000, 0);
        town.Building(BuildingType.Quarry, 48, 28);
        town.Until(() => town.Messenger(Purpose.AskToDig) != 0, 3 * Day);
        Assert.Null(Theirs(town, city));
        Assert.Empty(town.World.All<Grievance>());
        town.Answer(Purpose.AskToDig, answer);
        if (answer == Choice.Accept)
        {
            Assert.True(town.Feels(city).Trust > 0);
            town.Until(() => Theirs(town, city) != null, 2 * Day);
            Assert.Equal(1, ZoneOf(town, Theirs(town, city)!));
        }
        else if (answer == Choice.GiveGift)
        {
            AssertStoneCame(town, city);
        }
        else
        {
            Assert.True(town.Feels(city).Points(RelationCause.RefusedHelp) < 0);
            town.Run(2 * Day);
            Assert.Null(Theirs(town, city));
        }
    }

    [Theory]
    [InlineData(Choice.TakeAway)]
    [InlineData(Choice.GiveGift)]
    public void A_neighbor_speaks_when_we_dig_later_in_its_zone_and_little_is_left(Choice answer)
    {
        var (town, city) = Two(1_000, 0);
        // So far from their quarry, ours does not stand on their land. Else they would complain about the land.
        town.Building(BuildingType.Quarry, 53, 21).For(town, city);
        var ours = town.Building(BuildingType.Quarry, 45, 35);
        var (entity, zone) = town.World.All<Deposit>().Single();

        // With much stone in the ground, there is enough for both.
        town.Run(Day);
        Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.AskToShare);
        town.World.Set(entity, zone with { Left = 400 });
        town.Answer(Purpose.AskToShare, answer);
        Assert.True(town.Feels(city).Trust > 0);
        if (answer == Choice.GiveGift)
        {
            AssertStoneCame(town, city);
        }
        Assert.Equal(answer == Choice.TakeAway, !town.World.Has<Building>(ours) || town.World.Has<Demolition>(ours));
    }

    [Fact]
    public void A_messenger_who_finds_our_quarry_gone_goes_home_with_no_hard_feelings()
    {
        var (town, city) = Two(1_000, 0);
        town.Building(BuildingType.Quarry, 53, 21).For(town, city);
        var ours = town.Building(BuildingType.Quarry, 45, 35);
        var (entity, zone) = town.World.All<Deposit>().Single();
        town.World.Set(entity, zone with { Left = 400 });
        bool IsOut() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.AskToShare);
        town.Until(IsOut, 3 * Day);
        town.World.Destroy(ours);
        town.Until(() => !IsOut(), 3 * Day);
        Assert.Equal(0, town.Feels(city).Points(RelationCause.IgnoredMessenger));
    }

    // Our city had 60 stones, and it needs none. Theirs can use the present at once at a site.
    private static void AssertStoneCame(SmallTown town, int city)
    {
        var given = 60 - Pantry.Count(town.World, Ownership.FirstCity, Good.Stone);
        Assert.InRange(given, 1, 60);
        Assert.True(Pantry.Count(town.World, city, Good.Stone) >= given);
    }

    // They came to the zone between our two quarries. So they did not dig there first.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_city_that_dug_there_first_is_no_newcomer_with_a_second_quarry(bool wasFirst)
    {
        var town = new SmallTown(130, (_, r) => r is >= 20 and < 40 ? Ground.Stone : Ground.Grass, zones: (_, r) => r is >= 20 and < 40 ? (1, 60) : (0, 0));
        var city = town.City(90, 55);
        town.World.Set(town.Deposit(1, 1_000), new Deposit(1, Good.Stone, 400, 1_000, SmallTown.At(60, 30)));
        if (wasFirst)
        {
            town.Building(BuildingType.Quarry, 10, 28);
        }
        town.Building(BuildingType.Quarry, 100, 28).For(town, city);
        var second = town.Building(BuildingType.Quarry, 24, 28);
        town.Meet(city);
        Assert.Equal(wasFirst ? null : (Purpose.AskToShare, second.Id), Wish(town, city));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(100, false)]
    public void An_open_neighbor_still_asks_when_a_careful_one_trusts_us_too_little(int care, bool asks)
    {
        var (town, city, _) = InTheFog();
        Sights.Tell(town.World, Ownership.FirstCity, city, Teller.Messenger);
        town.World.Set(new Entity(city), new Character(50, 50, care));
        Relations.Change(town.World, city, Ownership.FirstCity, relation => relation with { Reasons = new([new(RelationPart.Trust, RelationCause.RefusedHelp, -200)]) });
        Assert.Equal(asks, Wish(town, city) != null);
    }

    [Fact]
    public void A_hot_neighbor_asks_again_sooner_than_a_patient_one()
    {
        long Next(int heat)
        {
            var (town, city, _) = InTheFog();
            town.World.Set(new Entity(city), new Character(heat, 50, 50));
            DigTalks.Home(town.World, city, new(Ownership.FirstCity, Purpose.AskToDig, 0, Stage.Return, 0, Load.None, Load.None) { Answer = Choice.Refuse }, false, (_, _) => { });
            return Relations.Of(town.World, city, Ownership.FirstCity).NextDig;
        }
        Assert.True(Next(90) < Next(10), $"{Next(90)} {Next(10)}");
    }

    // Both dig at the ends of a long zone, and the fog lies between them.
    private static (SmallTown Town, int City, Entity Ours) InTheFog()
    {
        var town = new SmallTown(130, (_, r) => r is >= 20 and < 40 ? Ground.Stone : Ground.Grass, zones: (_, r) => r is >= 20 and < 40 ? (1, 60) : (0, 0));
        var city = town.City(90, 55);
        town.Deposit(1, 1_000, heart: SmallTown.At(60, 30));
        var (entity, zone) = town.World.All<Deposit>().Single();
        town.World.Set(entity, zone with { Left = 400 });
        town.Building(BuildingType.Store, 14, 50);
        town.Building(BuildingType.Store, 88, 50).For(town, city);
        town.Building(BuildingType.Quarry, 100, 28).For(town, city);
        var ours = town.Building(BuildingType.Quarry, 10, 28);
        town.Meet(city);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        return (town, city, ours);
    }

    // Clay is good to have, but a city with a place of its own never asks for ours.
    [Fact]
    public void A_neighbor_asks_for_our_clay_only_after_it_looked_for_its_own()
    {
        var town = new SmallTown(130, (_, r) => r is >= 20 and < 30 ? Ground.Clay : Ground.Grass, zones: (_, r) => r is >= 20 and < 30 ? (1, 60) : (0, 0));
        var city = town.City(90, 55);
        var clay = town.Deposit(1, 1_000);
        town.World.Set(clay, new Deposit(1, Good.Clay, 1_000, 1_000, SmallTown.At(20, 25)));
        town.Building(BuildingType.Store, 14, 50);
        town.Building(BuildingType.Store, 88, 50).For(town, city);
        town.Building(BuildingType.ClayPit, 20, 23);
        town.Meet(city);
        Assert.Null(Wish(town, city));
        town.World.Set(new Entity(city), CityPlan.None with { NoPlace = new([BuildingType.ClayPit]) });
        Assert.Equal((Purpose.AskToDig, clay.Id), Wish(town, city));
    }

    private static (Purpose Purpose, int Subject)? Wish(SmallTown town, int city) =>
        DigTalks.Choose(town.World, city, Ownership.FirstCity, Relations.Of(town.World, city, Ownership.FirstCity), new());

    [Fact]
    public void A_neighbor_speaks_only_about_a_quarry_that_somebody_saw()
    {
        var (town, city, ours) = InTheFog();
        Assert.Null(Wish(town, city));
        Sights.Tell(town.World, Ownership.FirstCity, city, Teller.Messenger);
        Assert.Equal((Purpose.AskToShare, ours.Id), Wish(town, city));
    }

    [Fact]
    public void A_neighbor_believes_in_our_quarry_until_somebody_sees_that_it_is_gone()
    {
        var (town, city, ours) = InTheFog();
        int? Rival() => DigRights.Around(town.World, city, Good.Stone, new KnownBorders().For(town.World, city)).Single().Rival;
        Assert.Null(Rival());
        Sights.Tell(town.World, Ownership.FirstCity, city, Teller.Messenger);
        Assert.Equal(Ownership.FirstCity, Rival());
        town.World.Destroy(ours);
        Assert.Equal(Ownership.FirstCity, Rival());
        Outlook.HearWhatIsGone(town.World, city, Ownership.FirstCity);
        Assert.Null(Rival());
    }

    // A whole game: the player digs in each zone from the first day, and a mayor leads the other city.
    [Fact, Trait("Time", "Long")]
    public void In_a_real_game_with_scarce_stone_the_neighbor_asks_before_anything_worse()
    {
        var world = NewGame.Create(GameChoices.Land(3) with { Neighbors = [Civilization.Rome], Materials = Materials.Scarce }, GameRules.Systems());
        var city = world.All<City>().Single().Entity.Id;
        foreach (var (_, zone) in world.All<Deposit>().Where(item => item.Component.Good == Good.Stone).ToArray())
        {
            Construction.Found(world, PlaceIn(world, zone), true);
        }
        Journey? question = null;
        while (question is null && world.Now < 4 * Calendar.TicksPerYear)
        {
            world.Tick();
            foreach (var (person, journey) in world.All<Journey>().Where(item => item.Component.Stage == Stage.Wait).ToArray())
            {
                question ??= journey.Purpose == Purpose.AskToDig ? journey : null;
                OrderSystem.Give(world, new AnswerMessenger(person.Id, Journey.ChoicesOf(journey.Purpose)[0]));
            }
            Assert.DoesNotContain(world.All<Grievance>(), item => item.Component.Victim == city);
            Assert.True(Relations.Of(world, city, Ownership.FirstCity).Stance == Stance.Open);
        }
        Assert.NotNull(question);
        Assert.DoesNotContain(Ownership.All<Building>(world, city), item => item.Component.Type == BuildingType.Quarry);

        // Our answer opened the zone, so now it digs beside us.
        var mine = world.Get<Deposit>(new(question!.Subject)).Zone;
        while (Ownership.All<Building>(world, city).All(item => item.Component.Type != BuildingType.Quarry))
        {
            Assert.True(world.Now < 6 * Calendar.TicksPerYear, "It never built a quarry.");
            world.Tick();
        }
        Assert.Equal(mine, Digging.Under(world, Ownership.All<Building>(world, city).Single(item => item.Component.Type == BuildingType.Quarry).Component)!.Value.Deposit.Zone);
    }

    private static Building PlaceIn(World world, Deposit zone)
    {
        var heart = Cell.Of(zone.Heart);
        return Enumerable.Range(0, 41 * 41).Select(i => new Building(BuildingType.Quarry, heart.C - 20 + (i % 41), heart.R - 20 + (i / 41), 0))
            .OrderBy(place => Digging.Apart(place.Middle, zone.Heart))
            .First(place => Digging.Under(world, place)?.Deposit.Zone == zone.Zone && Placement.Check(world, place, Ownership.FirstCity) == Refusal.None);
    }
}
