using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// A peace lasts a season, a year or three years. The short one costs little, and the old wrongs only sleep in it.
public sealed class PeaceLengthTests
{
    private const int Day = DealTown.Day;

    private readonly DealTown _town = new();

    private Entity Wrong(int points)
    {
        var entity = _town.World.Create();
        _town.World.Set(entity, new Grievance(_town.City, 0, GrievanceCause.Violence, Zone.West, 0, SmallTown.At(70, 58), points, Talks.Refused, 0, 2));
        return entity;
    }

    private int Price(int seasons) => DealJudge.Of(_town.World, _town.City, 0, new([DealPart.PeaceFor(seasons)]), DealParts.None) is { Why: Objection.TooLittle, Wants: { } wants }
        ? wants.Items.Sum(part => part.Whole.Amount * Market.Value(part.Load.Good)) : 0;

    [Fact]
    public void A_longer_peace_costs_more_and_a_short_one_is_free_without_a_wrong()
    {
        Assert.Equal((0, 0), (Price(Peaces.Season), Price(Peaces.Year)));
        Assert.True(Price(Peaces.ThreeYears) > 0);
        Wrong(60);
        Assert.True(Price(Peaces.Season) > 0);
        Assert.True(Price(Peaces.Season) * 2 < Price(Peaces.Year));
        Assert.True(Price(Peaces.Year) < Price(Peaces.ThreeYears));
    }

    [Fact]
    public void After_a_season_the_old_wrong_wakes_up_and_the_doors_stay_open()
    {
        var wrong = Wrong(40);
        Outcomes.Close(_town.World, _town.City, 0);
        _town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.PeaceFor(Peaces.Season));
        Assert.Equal((Stance.Open, true), (_town.Feels.Stance, OldWrongs.IsAsleep(_town.World, wrong)));
        _town.Until(() => !DealRules.HavePeace(_town.World, 0, _town.City), Day + 200);
        Assert.Equal((40, Talks.Refused), (_town.World.Get<Grievance>(wrong).Points, _town.World.Get<Grievance>(wrong).Talks));
        Assert.Equal(Stance.Open, _town.Feels.Stance);
        Assert.Empty(_town.World.All<OldWrong>());
    }

    [Fact]
    public void Only_a_longer_peace_takes_the_place_of_a_shorter_one_and_it_pays_for_what_slept()
    {
        var wrong = Wrong(40);
        var dear = Price(Peaces.Year);
        var first = _town.Agree(0, [DealPart.PeaceFor(Peaces.Season)]);
        bool Can(int seasons) => DealRules.CanGive(_town.World, 0, _town.City, DealPart.PeaceFor(seasons));
        Assert.Equal((false, true, true), (Can(Peaces.Season), Can(Peaces.Year), Can(Peaces.ThreeYears)));
        Assert.Equal(dear, Price(Peaces.Year));

        var second = _town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.Peace);
        Assert.False(_town.World.Has<Deal>(first));
        Assert.Equal((false, false, true), (Can(Peaces.Season), Can(Peaces.Year), Can(Peaces.ThreeYears)));
        Assert.Equal(0, _town.Feels.Points(RelationCause.KeptDeal));
        _town.Until(() => _town.World.All<Promise>().Count == 1, 3 * Day);
        _town.Until(() => !_town.World.Has<Deal>(second), 5 * Day);
        Assert.Equal(Talks.Settled, _town.World.Get<Grievance>(wrong).Talks);
    }

    [Fact]
    public void Three_years_end_after_three_years()
    {
        _town.Agree(0, [DealPart.PeaceFor(Peaces.ThreeYears)]);
        Assert.Equal(_town.World.Now + (3L * Calendar.TicksPerYear), _town.World.All<Promise>().Single().Component.Due);
    }
}
