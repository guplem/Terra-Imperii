using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// After a no, the neighbor sends the offer that it would say yes to. It comes one time, as each other offer.
public sealed class OwnOfferTests
{
    private const int Day = DealTown.Day;

    // The neighbor builds, and it must still have stone at the end.
    private readonly DealTown _town = new(theirs: [(Good.Wood, 70), (Good.Bread, 90), (Good.Stone, 200)]);

    // Six stones for one log is too little.
    private static readonly DealParts Log = new([DealPart.Goods(Good.Wood, 1)]);
    private static readonly DealParts Stones = new([DealPart.Goods(Good.Stone, 3)]);

    private void Ask(DealParts? gives = null, DealParts? gets = null)
    {
        _town.Rest();
        Assert.Equal(Refusal.None, DealTalks.Propose(_town.World, 0, _town.City, gives ?? Log, gets ?? Stones));
        _town.Until(() => Squares.Open(_town.World, 0) == 0, 2 * Day);
        CloseAnswers();
    }

    // The player reads the answer and takes it off the list.
    private void CloseAnswers()
    {
        foreach (var (entity, deal) in _town.World.All<Deal>().Where(item => item.Component.State == DealState.Refused).ToArray())
        {
            Assert.Equal(0, deal.From);
            _town.World.Destroy(entity);
        }
    }

    private bool IsWaiting => DealTalks.IsWaiting(_town.World, _town.City, 0);

    [Fact]
    public void The_refusal_and_their_own_offer_come_as_two_things_at_almost_the_same_time()
    {
        Ask();
        Assert.True(_town.IsNews(NoticeKind.DealRefused));
        var home = _town.World.Now;
        _town.Until(() => IsWaiting, Day);
        Assert.InRange(_town.World.Now - home, 0, Day / 10);
        var offer = Assert.Single(_town.World.All<Deal>()).Component;
        Assert.Equal((_town.City, Stones), (offer.From, offer.Gives));

        // They would say yes to it, and the yearly limit of their proposals does not count it.
        Assert.Equal(Objection.None, DealJudge.Of(_town.World, _town.City, 0, offer.Gives, offer.Gets).Why);
        Assert.Empty(_town.World.All<LastProposal>());

        // The player can write the next order at any time.
        Assert.Equal(Refusal.None, DealTalks.Propose(_town.World, 0, _town.City, Log, Log));
    }

    [Fact]
    public void After_our_no_they_are_silent_about_it_for_a_season()
    {
        Ask();
        _town.Town.Answer(Purpose.Propose, Choice.Refuse);
        _town.Until(() => _town.World.All<Journey>().Count == 0, Day);
        Assert.Empty(_town.World.All<Deal>());

        // The same again has no new answer, and nobody walks for it.
        Assert.Equal(Refusal.AlreadyAnswered, DealTalks.Propose(_town.World, 0, _town.City, Log, Stones));

        // A little more is a new offer, but they do not repeat their price.
        Ask(gives: new([DealPart.Goods(Good.Bread, 1)]));
        Assert.Empty(_town.World.All<OwnOffer>());
        _town.Run(Day / 4);
        Assert.False(IsWaiting);

        // About another thing they talk.
        Ask(gets: new([DealPart.Goods(Good.Stone, 2), DealPart.Goods(Good.Bread, 1)]));
        // They bring the bread on the last afternoon of autumn, after the harvest. In winter nobody walks for a deal, so the
        // messenger leaves on the first morning of spring.
        _town.Until(() => IsWaiting, 2 * Day);
        _town.Until(() => _town.World.All<Silence>().Count == 0, 2 * Calendar.TicksPerSeason);
    }

    // Else two cities of the computer would offer to each other for ever.
    [Fact]
    public void Nobody_answers_such_an_offer_with_one_more()
    {
        var messenger = Ownership.All<Citizen>(_town.World, 0)[0].Entity;
        var journey = DealTalks.Offer(_town.World, 0, _town.City, Log, Stones, isAnswer: true)! with { Stage = Stage.Wait };
        DealTalks.Hear(_town.World, messenger, journey);
        Assert.Equal(Choice.Refuse, _town.World.Get<Journey>(messenger).Answer);
        Assert.Empty(_town.World.All<OwnOffer>());
    }

    [Fact]
    public void An_offer_that_nobody_can_carry_is_forgotten()
    {
        _town.World.Set(_town.World.Create(), new OwnOffer(_town.City, 0, Stones, Log, _town.World.Now));
        foreach (var (person, _) in Ownership.All<Needs>(_town.World, _town.City))
        {
            _town.World.Set(person, new Controlled());
        }
        _town.Run(Day * 3 / 4);
        Assert.Empty(_town.World.All<OwnOffer>());
        // It waits in their square for a while, as an order of the player.
        Assert.Equal(DealState.Waiting, Assert.Single(_town.World.All<Deal>()).Component.State);
        _town.Run(2 * Day);
        Assert.Empty(_town.World.All<Deal>());
    }

    [Fact]
    public void Their_own_offer_waits_while_another_messenger_of_theirs_is_here_or_the_doors_are_closed()
    {
        var other = Ownership.All<Citizen>(_town.World, _town.City)[0].Entity;
        _town.World.Set(other, new Journey(0, Purpose.Visit, 0, Stage.Wait, _town.World.Now, Load.None, Load.None));
        _town.World.Set(_town.World.Create(), new OwnOffer(_town.City, 0, Stones, Log, _town.World.Now));
        DealTalks.SendOwnOffers(_town.World);
        Assert.Empty(_town.World.All<Deal>());
        _town.World.Remove<Journey>(other);
        Outcomes.Close(_town.World, _town.City, 0);
        DealTalks.SendOwnOffers(_town.World);
        Assert.Empty(_town.World.All<Deal>());
        Relations.Change(_town.World, _town.City, 0, relation => relation with { Stance = Stance.Open });
        DealTalks.SendOwnOffers(_town.World);
        Assert.Single(_town.World.All<Deal>());
    }

    [Fact]
    public void Their_own_offer_comes_after_a_long_visit_and_does_not_wait_for_somebody_who_goes_home()
    {
        var other = Ownership.All<Citizen>(_town.World, _town.City)[0].Entity;
        _town.World.Set(_town.World.Create(), new OwnOffer(_town.City, 0, Stones, Log, _town.World.Now));
        for (var i = 0; i < Day; i += 100)
        {
            _town.World.Set(other, new Journey(0, Purpose.Visit, 0, Stage.Wait, _town.World.Now, Load.None, Load.None));
            _town.Run(100);
        }
        Assert.Single(_town.World.All<OwnOffer>());
        _town.World.Set(other, new Journey(0, Purpose.Visit, 0, Stage.Return, _town.World.Now, Load.None, Load.None));
        _town.Rest();
        DealTalks.SendOwnOffers(_town.World);
        Assert.Single(_town.World.All<Deal>());
    }

    [Fact]
    public void Each_offer_that_they_refused_stays_refused_for_a_season()
    {
        Ask();
        _town.Town.Answer(Purpose.Propose, Choice.Refuse);
        _town.Until(() => _town.World.All<Journey>().Count == 0, Day);
        Ask(gives: new([DealPart.Goods(Good.Bread, 1)]));
        Assert.Equal(Refusal.AlreadyAnswered, DealTalks.Propose(_town.World, 0, _town.City, Log, Stones));
    }

    // Nobody told us what they promised to a third city.
    [Fact]
    public void The_guess_does_not_know_their_promises_to_others()
    {
        _town.World.Set(_town.World.Create(), new Promise(0, _town.City, 77, DealPart.Goods(Good.Stone, 90), 90, _town.World.Now + Day));
        Assert.Equal(Objection.WeCannot, DealJudge.Of(_town.World, _town.City, 0, Stones, Log).Why);
        Assert.Equal(Objection.TooLittle, DealJudge.Guess(_town.World, _town.City, 0, Stones, Log)!.Why);
    }

    // The guess counts with what our people saw, and never with the true stores.
    [Fact]
    public void In_the_fog_the_guess_knows_only_what_our_messenger_saw()
    {
        Sights.Begin(_town.World, new Vision(true, true));
        Sights.Tell(_town.World, _town.City, 0, Teller.Friend);
        Verdict? Guess() => DealJudge.Guess(_town.World, _town.City, 0, Stones, Log);
        Assert.Null(Guess());
        Assert.Equal(Objection.None, DealJudge.Guess(_town.World, _town.City, 0, DealParts.None, Log)!.Why);
        Ask();
        Assert.Equal(Objection.TooLittle, Guess()!.Why);

        // They lost all of it, and we do not know it.
        _town.World.Set(_town.Theirs, Stock.Empty);
        Assert.Equal(Objection.TooLittle, Guess()!.Why);
        Assert.Equal(Objection.WeCannot, DealJudge.Of(_town.World, _town.City, 0, Stones, Log).Why);

        // Nobody sees who has a free home.
        Assert.Null(DealJudge.Guess(_town.World, _town.City, 0, new([DealPart.Family]), Log));
    }
}
