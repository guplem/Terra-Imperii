using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Homes;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// Each pair of cities has a story of its own, and the player still has a calm year.
public sealed partial class ManyCityTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Fed = [(Good.Bread, 100), (Good.Wood, 60), (Good.Straw, 30)];

    [GeneratedRegex(@"(?:All<City>\(\)|Ownership\.Cities\([\w.]+\))(?:\.Skip\(1\))?(?:\s*\[|\s*is \[|[^;{}]*\.(?:First|Single|Last)(?:OrDefault)?\()")]
    private static partial Regex OnlyOne();

    // Ours is in the west, Veii in the east and Caere between them in the north.
    private static (SmallTown Town, int Veii, int Caere) Three((Good, int)[] veii, (Good, int)[] caere)
    {
        var (town, one, _, _) = Neighbors.Two(Fed, veii);
        var two = town.City(55, 15, "Caere");
        town.Building(BuildingType.Store, 53, 10, 0, caere).For(town, two);
        town.Building(BuildingType.Well, 59, 10).For(town, two);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(53 + i, 18).For(town, two);
        }
        return (town, one, two);
    }

    private static Relation Feels(SmallTown town, int from, int to) => Relations.Of(town.World, from, to);

    [Fact]
    public void Two_neighbors_greet_each_other_and_each_keeps_its_own_opinion()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        town.Until(() => Feels(town, veii, caere).Trust > 0 && Feels(town, caere, veii).Trust > 0, 3 * Day);
        Relations.Remember(town.World, veii, caere, RelationPart.Trust, RelationCause.Insult, -30);
        Assert.True(Feels(town, veii, caere).Trust < 0);
        Assert.True(Feels(town, caere, veii).Trust > 0);
        Assert.Equal(0, Feels(town, veii, Ownership.FirstCity).Points(RelationCause.Insult));
    }

    [Fact]
    public void Two_neighbors_trade_and_both_are_glad_about_it()
    {
        var (town, veii, caere) = Three([(Good.Bread, 300), (Good.Stone, 0)], [(Good.Bread, 80), (Good.Stone, 200)]);
        town.World.Set(town.World.Create(), new Agreement(veii, caere, new(Good.Bread, 12), new(Good.Stone, 2), 1, true, 0, 0, 0));
        town.Until(() => Feels(town, veii, caere).Trade > 0 && Feels(town, caere, veii).Points(RelationCause.KeptAgreement) > 0, 2 * Day);
        Assert.True(Feels(town, caere, veii).Points(RelationCause.Agreements) > 0);
        Assert.Equal(0, Feels(town, caere, Ownership.FirstCity).Trade);
    }

    [Fact]
    public void A_neighbor_answers_a_complaint_of_another_one_and_gives_the_land_back()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        Relations.Change(town.World, veii, caere, relation => relation with { LastMessage = 0 });
        var guest = town.Building(BuildingType.Hut, 80, 44).For(town, caere);
        town.Until(() => town.World.All<Grievance>().Any(item => item.Component.Victim == veii && item.Component.Offender == caere), Day);
        town.Until(() => !town.World.Has<Building>(guest), 6 * Day);
        town.Until(() => Feels(town, veii, caere).Points(RelationCause.LandReturned) > 0, Day);

        // It is their quarrel, so nobody blames us or thanks us for it. Trust also falls when we do not answer a messenger.
        Assert.DoesNotContain(town.World.All<Grievance>(), item => item.Component.Offender == Ownership.FirstCity);
        Assert.Equal(0, Feels(town, veii, Ownership.FirstCity).Points(RelationCause.LandReturned));
    }

    [Theory]
    [InlineData(Purpose.Visit, 0, Choice.Welcome)]
    [InlineData(Purpose.Visit, 60, Choice.GiveGift)]
    [InlineData(Purpose.Visit, -60, Choice.SendAway)]
    [InlineData(Purpose.AskForFood, 0, Choice.GiveGift)]
    [InlineData(Purpose.AskForFood, -60, Choice.Refuse)]
    [InlineData(Purpose.OfferTrade, 0, Choice.Accept)]
    [InlineData(Purpose.OfferTrade, -60, Choice.Refuse)]
    [InlineData(Purpose.OfferView, 60, Choice.Pay)]
    [InlineData(Purpose.OfferView, 0, Choice.Refuse)]
    [InlineData(Purpose.OfferPeace, -60, Choice.Accept)]
    [InlineData(Purpose.Warn, -60, Choice.TakeAway)]
    [InlineData(Purpose.Complain, 0, Choice.TakeAway)]
    [InlineData(Purpose.Complain, -60, Choice.Refuse)]
    [InlineData(Purpose.ComplainOfTrees, 0, Choice.Pay)]
    [InlineData(Purpose.WarnOfTrees, -60, Choice.Pay)]
    public void The_answer_of_a_neighbor_follows_what_it_feels(Purpose purpose, int trust, Choice answer)
    {
        var (town, veii, caere) = Three(Fed, Fed);
        town.World.Set(new(veii), new Character(80, 50, 50));
        Relations.Remember(town.World, veii, caere, RelationPart.Trust, RelationCause.Visits, trust, 100);
        Assert.Equal(answer, Replies.Wishes(town.World, veii, caere, new(veii, purpose, 0, Stage.Wait, 0, Load.None, Load.None))[0]);
    }

    [Fact]
    public void A_neighbor_with_empty_stores_gives_nothing_away()
    {
        var (town, veii, caere) = Three([], Fed);
        Assert.Equal([Choice.Refuse], Replies.Wishes(town.World, veii, caere, new(veii, Purpose.AskForFood, 0, Stage.Wait, 0, Load.None, Load.None)));
    }

    [Fact]
    public void One_quarrel_of_three_does_not_keep_the_families_away_but_half_of_the_neighbors_do()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        var third = town.City(20, 90, "Gabii");
        town.Settler(20, 92).For(town, third);
        void Close(int city) => Relations.Change(town.World, city, Ownership.FirstCity, relation => relation with { Stance = Stance.Closed });
        Close(veii);
        Assert.False(Relations.IsShunned(town.World, Ownership.FirstCity));
        Close(caere);
        Assert.True(Relations.IsShunned(town.World, Ownership.FirstCity));
        Assert.Equal([veii, caere], Relations.ClosedTo(town.World, Ownership.FirstCity));
    }

    [Fact]
    public void The_news_of_two_neighbors_are_two_notices_and_say_who_it_was()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        foreach (var city in (int[])[veii, caere, veii])
        {
            Outcomes.Close(town.World, city, Ownership.FirstCity);
        }
        Assert.Equal(
            [(veii, 2), (caere, 1)],
            town.World.All<Notice>().Where(item => item.Component.Kind == NoticeKind.DoorsClosed).Select(item => (item.Component.Place, item.Component.Count)));
    }

    [Fact, Trait("Time", "Long")]
    public void Three_neighbors_bring_no_more_messengers_than_one_and_each_of_them_comes()
    {
        var world = NewGame.Create(GameChoices.Land(4) with { Neighbors = [Civilization.Rome, Civilization.Egypt, Civilization.Rome] }, GameRules.Systems());
        List<(int City, bool IsOurs)> came = [];
        HashSet<int> waiting = [];
        while (world.Now < Calendar.TicksPerYear)
        {
            foreach (var (person, journey) in world.All<Journey>())
            {
                if (journey.Stage != Stage.Wait)
                {
                    waiting.Remove(person.Id);
                }
                else if (waiting.Add(person.Id))
                {
                    came.Add((Ownership.Of(world, person), journey.Host == Ownership.FirstCity));
                    if (journey.Host == Ownership.FirstCity)
                    {
                        OrderSystem.Give(world, new AnswerMessenger(person.Id, journey.Choices[0]));
                    }
                }
            }
            world.Tick();
        }
        Assert.InRange(came.Count(item => item.IsOurs), 2, 4);
        Assert.Equal(3, came.Where(item => item.IsOurs).Select(item => item.City).Distinct().Count());
        Assert.Contains(came, item => !item.IsOurs);

        // The cities of the player and of the computer still live, and each one has an opinion about each other one.
        Assert.All(world.All<City>(), city => Assert.True(Ownership.All<Citizens.Citizen>(world, city.Entity.Id).Count >= 14));
        Assert.Equal(9, world.All<Relation>().Count);
    }

    [Fact]
    public void For_a_city_of_the_computer_the_player_is_a_neighbor_too()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        var gabii = town.City(20, 90, "Gabii");
        town.Settler(20, 92).For(town, gabii);
        void Close(int city) => Relations.Change(town.World, city, veii, relation => relation with { Stance = Stance.Closed });
        Close(caere);
        Assert.False(Relations.IsShunned(town.World, veii));
        Close(gabii);
        Assert.True(Relations.IsShunned(town.World, veii));
    }

    [Fact]
    public void Two_neighbors_have_one_trade_and_a_city_has_time_for_only_two_of_them()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        var (gabii, ardea) = (town.City(20, 90, "Gabii"), town.City(90, 90, "Ardea"));
        void Trade(int carrier, int partner) =>
            town.World.Set(town.World.Create(), new Agreement(carrier, partner, new(Good.Bread, 12), new(Good.Stone, 2), 1, true, 0, 0, 0));
        Trade(caere, veii);
        Assert.False(Market.HasRoom(town.World, veii, caere));
        Trade(veii, Ownership.FirstCity);
        Assert.True(Market.HasRoom(town.World, veii, gabii));
        Trade(gabii, veii);
        Assert.False(Market.HasRoom(town.World, veii, ardea));
        Assert.True(Market.HasRoom(town.World, veii, Ownership.FirstCity));
    }

    [Fact]
    public void Only_two_carriers_walk_to_another_neighbor_and_more_to_us()
    {
        var (town, veii, caere) = Three(Fed, [(Good.Bread, 100), (Good.Stone, 200)]);
        for (var i = 0; i < 40; i++)
        {
            town.Settler(80 + (i % 20), 62 + (i / 20)).For(town, veii);
        }
        int Carriers(int partner, Good good) =>
            Market.Party(town.World, new(veii, partner, Load.None, new(good, 2), 1, true, 0, 0, 0, Owed: 9)).Carriers;
        Assert.Equal(2, Carriers(caere, Good.Stone));
        Assert.Equal(4, Carriers(Ownership.FirstCity, Good.Wood));
    }

    // Someone of the other city stands at the door. The answer comes from the whole game, whoever gives it.
    private static Choice AnswerOf(SmallTown town, int host, int guest, Journey journey)
    {
        var messenger = Ownership.All<Citizens.Citizen>(town.World, guest)[0].Entity;
        town.World.Set(messenger, journey with { Host = host, Stage = Stage.Wait, Since = town.World.Now });
        var answer = Choice.None;
        town.Until(() => (answer = town.World.Get<Journey>(messenger).Answer) != Choice.None, 400);
        return answer;
    }

    private static Journey Asks(Purpose purpose, Load goods, int subject = 0) => new(0, purpose, subject, Stage.Wait, 0, Load.None, goods);

    [Theory]
    [InlineData(Purpose.OfferTrade, Choice.Refuse)]
    [InlineData(Purpose.Visit, Choice.SendAway)]
    [InlineData(Purpose.AskForFood, Choice.Refuse)]
    [InlineData(Purpose.OfferView, Choice.Refuse)]
    public void An_angry_neighbor_answers_so_also_when_its_mayor_thinks_next(Purpose purpose, Choice answer)
    {
        var (town, veii, caere) = Three(Fed, Fed);
        Relations.Remember(town.World, veii, caere, RelationPart.Trust, RelationCause.Insult, -60, 100);
        town.Until(() => (town.World.Now + (veii * 7) + 5) % Mayors.Now.Interval == 0, Mayors.Now.Interval);
        var offer = town.World.Create();
        town.World.Set(offer, new Agreement(caere, veii, new(Good.Bread, 12), new(Good.Bread, 3), 1, false, town.World.Now, 0, 0));
        Assert.Equal(answer, AnswerOf(town, veii, caere, Asks(purpose, new(Good.Bread, 3), offer.Id)));
    }

    [Theory]
    [InlineData(Purpose.Complain, false, Choice.Apologize)]
    [InlineData(Purpose.Warn, false, Choice.Pay)]
    [InlineData(Purpose.Complain, true, Choice.TakeAway)]
    public void A_neighbor_keeps_the_last_building_of_its_kind(Purpose purpose, bool hasMore, Choice answer)
    {
        var (town, veii, caere) = Three(Fed, Fed);
        var quarry = town.Building(BuildingType.Quarry, 80, 44).For(town, caere);
        if (hasMore)
        {
            town.Building(BuildingType.Quarry, 48, 20).For(town, caere);
        }
        var wrong = town.World.Create();
        town.World.Set(wrong, new Grievance(veii, caere, GrievanceCause.Building, Zone.West, quarry.Id, town.World.Get<Building>(quarry).Middle, 30, Talks.None, 0, 0, true));
        Assert.Equal(answer, AnswerOf(town, caere, veii, Asks(purpose, new(Good.Wood, 2), wrong.Id)));
        Assert.Equal(answer == Choice.TakeAway, town.World.Has<Demolition>(quarry));
    }

    [Theory]
    [InlineData(6, Choice.Refuse)]
    [InlineData(200, Choice.GiveGift)]
    public void A_neighbor_gives_wood_only_when_its_own_people_stay_warm(int wood, Choice answer)
    {
        var (town, veii, caere) = Three([(Good.Bread, 100), (Good.Wood, wood)], Fed);
        // One family, and one winter day of it takes five logs.
        town.World.Set(town.Building(BuildingType.Hut, 80, 60).For(town, veii), new Household(4, false, 0, false, false));
        Assert.Equal(answer, AnswerOf(town, veii, caere, Asks(Purpose.AskForWood, new(Good.Wood, 2))));
    }

    [Theory]
    [InlineData(Purpose.AskToDig, 0, Choice.Accept)]
    [InlineData(Purpose.AskToDig, -60, Choice.Refuse)]
    [InlineData(Purpose.AskToShare, 0, Choice.GiveGift)]
    [InlineData(Purpose.AskToShare, -60, Choice.Refuse)]
    public void A_neighbor_answers_another_one_about_the_stone(Purpose purpose, int trust, Choice answer)
    {
        var (town, veii, caere) = Three([.. Fed, (Good.Stone, 60)], Fed);
        Relations.Remember(town.World, veii, caere, RelationPart.Trust, RelationCause.Insult, trust, 100);
        var quarry = town.Building(BuildingType.Quarry, 80, 44).For(town, veii);
        Assert.Equal(answer, AnswerOf(town, veii, caere, Asks(purpose, new(Good.Stone, 3), quarry.Id)));
    }

    [Fact]
    public void A_neighbor_with_little_stone_keeps_its_only_quarry()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        var quarry = town.Building(BuildingType.Quarry, 80, 44).For(town, veii);
        Assert.Equal(Choice.Refuse, AnswerOf(town, veii, caere, Asks(Purpose.AskToShare, new(Good.Stone, 3), quarry.Id)));
        Assert.False(MayorAnswers.CanAfford(town.World, veii, Asks(Purpose.AskToShare, new(Good.Stone, 3), quarry.Id), Choice.TakeAway));
    }

    [Fact]
    public void Closed_doors_end_the_trade_of_both_cities_but_not_the_debt_of_the_one_that_closes()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        Entity Add(Agreement deal)
        {
            var entity = town.World.Create();
            town.World.Set(entity, deal);
            return entity;
        }
        var trade = Add(new(veii, caere, new(Good.Bread, 12), new(Good.Stone, 2), 1, true, 0, 0, 0));
        var debt = Add(new(veii, caere, Load.None, new(Good.Stone, 2), 1, true, 0, 0, 0, Owed: 3));
        Outcomes.Close(town.World, caere, veii);
        Assert.False(town.World.Has<Agreement>(trade));
        Assert.True(town.World.Has<Agreement>(debt));
    }

    [Fact]
    public void The_trade_with_a_city_that_nobody_lives_in_ends_and_makes_room_for_another_one()
    {
        var (town, veii, caere) = Three(Fed, Fed);
        foreach (var empty in (int[])[town.City(20, 90, "Gabii"), town.City(90, 90, "Ardea")])
        {
            town.World.Set(town.World.Create(), new Agreement(veii, empty, new(Good.Bread, 12), new(Good.Stone, 2), 1, true, 0, 0, 0));
        }
        Assert.False(Market.HasRoom(town.World, veii, caere));
        town.Run(200);
        Assert.True(Market.HasRoom(town.World, veii, caere));
    }

    [Theory]
    [InlineData("var city = world.All<City>()[0];")]
    [InlineData("var city = world.All<City>().Select(item => item.Entity.Id).First();")]
    [InlineData("var city = Ownership.Cities(world)[1];")]
    [InlineData("var city = Ownership.Cities(world).Skip(1).FirstOrDefault();")]
    public void The_check_finds_code_that_takes_the_first_neighbor(string line) => Assert.Matches(OnlyOne(), line);

    // One neighbor is only a small list. Code that takes the first city would forget the others.
    [Fact, Trait("Time", "Long")]
    public void No_code_asks_for_the_only_neighbor()
    {
        var source = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "../../../../src"));
        var files = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).ToArray();
        Assert.True(files.Length > 300);

        // These two make a scene for a picture: one city is enough for a raid or a duel.
        string[] scenes = ["DemoRaid.cs", "DuelScene.cs"];
        Assert.Equal([], files.Where(file => OnlyOne().IsMatch(File.ReadAllText(file))).Select(Path.GetFileName).Except(scenes));
    }

    private static string Here([CallerFilePath] string here = "") => here;
}
