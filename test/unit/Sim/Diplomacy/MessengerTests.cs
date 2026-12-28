using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

public sealed class MessengerTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    [Fact]
    public void A_neighbor_sends_a_real_person_who_greets_and_the_player_reads_it()
    {
        var (town, city, ours, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.Visitor() != null, 2 * Day);
        var person = new Entity(town.Messenger(Purpose.Greet));
        Assert.Equal(city, Ownership.Of(town.World, person));
        var (at, door) = (Cell.Of(town.World.Get<Position>(person)), town.World.Get<Building>(ours).Entrance);
        Assert.True(Math.Abs(at.C - door.C) + Math.Abs(at.R - door.R) <= 3);
        town.Run(120);
        Assert.Equal(person.Id, town.World.All<Notice>().Single(item => item.Component.Kind == NoticeKind.MessengerWaits).Component.Place);
    }

    [Theory]
    [InlineData(Choice.Welcome, RelationCause.Welcome, 1)]
    [InlineData(Choice.SendAway, RelationCause.SentAway, -1)]
    [InlineData(Choice.GiveGift, RelationCause.Gift, 1)]
    public void The_answer_to_the_first_visit_counts_when_the_messenger_is_home(Choice choice, RelationCause cause, int sign)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.Visitor() != null, 2 * Day);
        var person = new Entity(town.Messenger(Purpose.Greet));
        town.Order(new AnswerMessenger(person.Id, choice));
        town.Run(100);
        Assert.Empty(town.Feels(city).Reasons.Items);
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.Equal(sign, Math.Sign(town.Feels(city).Points(cause)));
        Assert.Equal(sign, Math.Sign(town.Feels(city).Trust));
    }

    [Fact]
    public void A_messenger_with_no_answer_goes_home_and_the_city_remembers_it()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.Visitor() != null, 2 * Day);
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        Assert.True(town.Feels(city).Points(RelationCause.IgnoredMessenger) < 0);
    }

    [Fact]
    public void A_quarry_on_the_land_of_a_neighbor_brings_a_complaint_and_no_war()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var quarry = town.Building(BuildingType.Quarry, 68, 53);
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 2 * Day);
        Assert.Equal(quarry.Id, town.World.Get<Grievance>(new(town.Visitor()!.Subject)).Place);
        Assert.True(Grievances.Total(town.World, city, Ownership.FirstCity, Zone.West) >= 30);
        Assert.Equal(0, Grievances.Total(town.World, city, Ownership.FirstCity, Zone.East));
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
    }

    [Theory]
    [InlineData(Choice.Refuse, Talks.Refused, -1)]
    [InlineData(Choice.Apologize, Talks.Apologized, 1)]
    public void Words_about_the_land_change_the_grievance_and_the_trust(Choice choice, Talks talks, int sign)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        town.Building(BuildingType.Hut, 78, 60);
        town.Answer(Purpose.Complain, choice);
        Assert.Equal(talks, Wrong(town, city).Talks);
        Assert.Equal(sign, Math.Sign(town.Feels(city).Trust));
    }

    [Theory]
    [InlineData(0, RelationCause.Apology, 1, Talks.Apologized)]
    [InlineData(1, RelationCause.EmptyApology, -1, Talks.Apologized)]
    [InlineData(2, RelationCause.Insult, -1, Talks.Refused)]
    public void The_first_excuse_helps_the_second_one_does_not_and_the_third_one_is_an_insult_also_with_good_trade(
        int before, RelationCause cause, int sign, Talks talks)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city, new RelationReason(RelationPart.Trade, RelationCause.Exchanges, 400));
        Relations.Change(town.World, city, 0, relation => relation with { Excuses = before });
        town.Building(BuildingType.Mill, 78, 60);
        town.Answer(Purpose.Complain, Choice.Apologize);
        Assert.Equal(sign, Math.Sign(town.Feels(city).Points(cause)));
        Assert.Equal((talks, before + 1), (Wrong(town, city).Talks, town.Feels(city).Excuses));
    }

    [Fact]
    public void An_honest_act_repairs_more_than_words_and_the_old_insults_lose_half()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Insult, -200));
        Relations.Change(town.World, city, 0, relation => relation with { Excuses = 3 });
        town.Building(BuildingType.Hut, 78, 60);
        town.Answer(Purpose.Complain, Choice.TakeAway);
        town.Until(() => town.Feels(city).Points(RelationCause.LandReturned) > 5, 2 * Day);
        Assert.InRange(town.Feels(city).Points(RelationCause.Insult), -10, -5);
        Assert.Equal(0, town.Feels(city).Excuses);
    }

    [Fact]
    public void Good_trade_makes_a_neighbor_patient_but_not_for_ever()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        var mill = town.Building(BuildingType.Mill, 78, 60);
        bool Warns(int asked)
        {
            var copy = town.World.Copy(GameRules.Systems());
            copy.Set(copy.Create(), new Relation(city, 0, new([new(RelationPart.Trade, RelationCause.Exchanges, 600)]), LastMessage: 0));
            copy.Set(copy.Create(), new Grievance(
                city, 0, GrievanceCause.Building, Zone.Center, mill.Id, SmallTown.At(78, 60), 20, Talks.Refused, -2 * Day, asked, true));
            for (var i = 0; i < Day + DiplomacySystem.LastStart; i++)
            {
                copy.Tick();
            }
            return copy.All<Journey>().Any(item => item.Component.Purpose == Purpose.Warn);
        }

        Assert.False(Warns(1));
        Assert.True(Warns(6));
    }

    [Fact]
    public void The_promise_to_leave_starts_the_work_and_the_land_comes_back()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var hut = town.Building(BuildingType.Hut, 78, 60);
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 2 * Day);
        town.Order(new AnswerMessenger(town.Messenger(Purpose.Complain), Choice.TakeAway));
        town.Run(2);
        Assert.True(town.World.Has<Demolition>(hut));
        town.Until(() => town.Feels(city).Points(RelationCause.LandReturned) > 0, 2 * Day);
        Assert.False(town.World.Has<Building>(hut));
        Assert.Equal(0, Wrong(town, city).Place);
    }

    [Fact]
    public void A_broken_promise_costs_more_than_a_refusal()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var hut = town.Building(BuildingType.BrickHouse, 78, 60);
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 2 * Day);
        town.Order(new AnswerMessenger(town.Messenger(Purpose.Complain), Choice.TakeAway));
        town.Run(2);
        town.Order(new CancelSite(hut.Id));
        town.Until(() => town.Feels(city).Trust <= -15, Day);
        Assert.Equal(Talks.Refused, Wrong(town, city).Talks);
    }

    [Fact]
    public void After_a_refusal_comes_a_warning_and_then_the_doors_close_and_no_trade_is_left()
    {
        var (town, city, _, _) = Neighbors.Two(Full, [(Good.Bread, 60), (Good.Wood, 30)]);
        town.Meet(city);

        // The talks last for days. With no home, a cold night can leave nobody who is well enough to bring the warning.
        town.Building(BuildingType.Hut, 14, 64, 2);
        town.Building(BuildingType.Hut, 88, 64, 2).For(town, city);

        // A question for wood in autumn would come before the warning.
        Relations.Change(town.World, city, 0, relation => relation with { NextAsk = 90 * Day });
        town.Building(BuildingType.Quarry, 78, 60);
        var agreement = town.World.Create();
        town.World.Set(agreement, new Agreement(city, 0, new(Good.Bread, 1), new(Good.Wood, 1), 1, true, 90 * Day, 0, 0));
        town.Answer(Purpose.Complain, Choice.Refuse);
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
        town.Answer(Purpose.Warn, Choice.Refuse, 5 * Day);
        Assert.Equal(Stance.Closed, town.Feels(city).Stance);
        Assert.False(town.World.Has<Agreement>(agreement));
        town.Run(160);
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeStopped);
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.NoFamilies);
    }

    [Fact]
    public void Doors_that_close_with_no_trade_end_no_trade_and_a_later_warning_does_not_close_them_again()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var quarry = town.Building(BuildingType.Quarry, 78, 60);
        town.World.Set(town.World.Create(), new Grievance(
            city, 0, GrievanceCause.Building, Zone.West, quarry.Id, SmallTown.At(78, 60), 30, Talks.Refused, -2 * Day, 1, true));
        // A debt is no trade.
        town.World.Set(town.World.Create(), new Agreement(city, 0, Load.None, new(Good.Wood, 2), 1, true, 90 * Day, 0, 0, 2));
        town.Answer(Purpose.Warn, Choice.Refuse);
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.DoorsClosed);
        Assert.DoesNotContain(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeStopped);
        var (talk, wrong) = Grievances.Of(town.World, city, 0)[0];
        town.World.Set(talk, wrong with { Since = -20 * Day });
        Relations.Change(town.World, city, 0, relation => relation with { LastMessage = -20 * Day });
        town.Until(() => town.Messenger(Purpose.Warn) != 0, 3 * Day);
        Assert.Equal("message.Warn.Closed", town.Visitor()!.Key);
    }

    // The same refusal, two days later: a proud neighbor warns, and one with something to lose does not.
    [Theory]
    [InlineData(RelationPart.Trade, 0, true)]
    [InlineData(RelationPart.Trade, 60, false)]
    [InlineData(RelationPart.Fear, 60, false)]
    public void A_neighbor_that_fears_us_or_earns_from_us_does_not_threaten(RelationPart part, int points, bool warns)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city, new RelationReason(part, RelationCause.Exchanges, points * 10));
        var mill = town.Building(BuildingType.Mill, 78, 60);
        town.World.Set(town.World.Create(), new Grievance(
            city, 0, GrievanceCause.Building, Zone.Center, mill.Id, SmallTown.At(78, 60), 20, Talks.Refused, -2 * Day));
        var isWarned = false;
        for (var i = 0; i < 2 * Day; i += 50)
        {
            town.Run(50);
            isWarned |= town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Warn);
        }
        Assert.Equal(warns, isWarned);
    }

    [Fact]
    public void Nobody_travels_in_winter()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Remove<Needs>(person);
        }
        town.WaitUntil((3 * Day) + 1);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(88 + i, 60).For(town, city);
        }
        town.Run(2_500);
        Assert.Empty(town.World.All<Journey>());
    }

    [Theory]
    [InlineData(60, Talks.Settled)]
    [InlineData(0, Talks.Refused)]
    public void The_messenger_takes_the_first_load_and_carriers_fetch_the_rest_of_the_payment(int left, Talks talks)
    {
        var (town, city, ours, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        town.World.Set(town.World.Create(), new Grievance(
            city, 0, GrievanceCause.Building, Zone.West, town.Building(BuildingType.Quarry, 78, 60).Id, SmallTown.At(78, 60), 30, Talks.Refused, -2 * Day, 1, true));
        Relations.Change(town.World, city, 0, relation => relation with { Excuses = 2 });
        town.Until(() => town.Messenger(Purpose.Warn) != 0, 2 * Day);
        var price = town.Visitor()!;
        Assert.True(price.Loads > 3);
        town.Answer(Purpose.Warn, Choice.Pay);
        Assert.Equal((Talks.Settled, price.Loads - 1), (Wrong(town, city).Talks, Assert.Single(town.World.All<Agreement>()).Component.Owed));
        var before = town.Stored(ours, price.Price.Good);
        if (left == 0)
        {
            town.World.Set(ours, new Stock(Amounts.Of((Good.Bread, 60))));
        }
        Assert.Equal(0, town.Feels(city).Excuses);
        // The last load. The people of this test have no homes, so they would not live through the winter.
        var (debt, last) = town.World.All<Agreement>()[0];
        town.World.Set(debt, last with { Owed = 1, Missed = 2 });
        town.Until(() => !town.World.Has<Agreement>(debt), 2 * Day);
        Assert.Equal(talks, Wrong(town, city).Talks);
        Assert.Equal(left == 0 ? 0 : before - price.Gets.Amount, town.Stored(ours, price.Price.Good));
    }

    [Fact]
    public void Behind_closed_doors_the_messengers_come_only_after_a_long_silence()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.World.Set(town.World.Create(), new Relation(city, 0, RelationReasons.None, Stance.Closed, 0, 0));
        town.Building(BuildingType.Mill, 78, 60);
        town.Run(2 * Day + 1_800);
        Assert.Equal(0, town.Feels(city).LastMessage);
    }

    [Fact]
    public void A_closed_city_offers_peace_when_the_land_is_free()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.World.Set(town.World.Create(), new Relation(city, 0, RelationReasons.None, Stance.Closed, -Day, 0));
        town.Answer(Purpose.OfferPeace, Choice.Accept);
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
    }

    [Fact]
    public void A_wrong_answer_changes_nothing()
    {
        var (town, _, _, _) = Neighbors.Two([], Fed);
        town.Until(() => town.Visitor() != null, 2 * Day);
        var person = town.Messenger(Purpose.Greet);
        foreach (var choice in (Choice[])[Choice.Pay, Choice.GiveGift, Choice.None, (Choice)99])
        {
            town.Order(new AnswerMessenger(person, choice));
        }
        town.Run(2);
        Assert.Equal(Choice.None, town.Visitor()!.Answer);
        Assert.Equal(
            [Refusal.WrongPlace, Refusal.NothingThere, Refusal.Malformed, Refusal.Malformed],
            town.World.All<RefusedOrder>().OrderBy(item => item.Entity.Id).Select(item => item.Component.Reason));
    }

    [Fact]
    public void Old_reasons_and_old_wrongs_fade()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.BrokenPromise, -300));
        town.World.Set(town.World.Create(), new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 60), 3, Talks.None, 0));
        town.Run((3 * Day) + 500);
        Assert.InRange(town.Feels(city).Points(RelationCause.BrokenPromise), -27, -20);
        Assert.Empty(Grievances.Of(town.World, city, 0));
    }

    private static Grievance Wrong(SmallTown town, int city) => Grievances.Of(town.World, city, Ownership.FirstCity).Single().Grievance;
}
