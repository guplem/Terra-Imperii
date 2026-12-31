using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Notices;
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
        _town.Until(() => !DealRules.HavePeace(_town.World, 0, _town.City), Calendar.TicksPerSeason + 200);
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
        Assert.Equal(Talks.Settled, _town.World.Get<Grievance>(wrong).Talks);
        _town.Until(() => !_town.World.Has<Deal>(second), Calendar.TicksPerYear + Day);
    }

    // Else a player could agree a new peace again and again, and each one would count at once.
    [Fact]
    public void A_replaced_peace_is_no_kept_deal_but_the_goods_that_came_with_it_are()
    {
        int Kept(int city) => Statistics.Of(_town.World, city).Total[Statistic.DealsKept];
        _town.Agree(0, [DealPart.PeaceFor(Peaces.Season)]);
        var second = _town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.Peace);
        Assert.Equal(0, Kept(0));
        _town.Until(() => _town.World.All<Promise>().Count == 1, 3 * Day);
        Assert.Equal(0, Kept(0));
        _town.Agree(0, [DealPart.PeaceFor(Peaces.ThreeYears)]);
        Assert.False(_town.World.Has<Deal>(second));
        Assert.Equal((1, 1), (Kept(0), Kept(_town.City)));
    }

    [Fact]
    public void A_frightened_city_pays_less_for_a_season_than_for_a_year()
    {
        Relations.Remember(_town.World, _town.City, 0, RelationPart.Fear, RelationCause.Defiance, 60, 20);
        int Pays(int seasons) => Enumerable.Range(1, 12).TakeWhile(loads => DealJudge.Of(_town.World, _town.City, 0, new([DealPart.Goods(Good.Wood, loads)]), new([DealPart.PeaceFor(seasons)])).Why == Objection.None).Count();
        Assert.True(Pays(Peaces.Season) < Pays(Peaces.Year));
    }

    // A player could buy a season for a quarter of the price and end it at once.
    [Theory]
    [InlineData("end")]
    [InlineData("attack")]
    [InlineData("doors")]
    public void What_sleeps_wakes_up_too_when_the_short_peace_ends_early(string how)
    {
        var wrong = Wrong(40);
        var deal = _town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.PeaceFor(Peaces.Season));
        DealRules.Keep(_town.World, _town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods).Entity);
        switch (how)
        {
            case "end": Assert.Equal(Refusal.None, DealRules.End(_town.World, deal, 0)); break;
            case "attack": DealRules.Attacked(_town.World, _town.City, 0); break;
            default: DealRules.DropAll(_town.World, 0, _town.City); break;
        }
        Assert.Equal((40, Talks.Refused), (_town.World.Get<Grievance>(wrong).Points, _town.World.Get<Grievance>(wrong).Talks));
        Assert.Empty(_town.World.All<OldWrong>());
    }

    // The price can come later than the end of a short peace.
    [Fact]
    public void Nobody_breaks_a_peace_that_is_over()
    {
        var deal = _town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.PeaceFor(Peaces.Season));
        var peace = _town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Peace).Entity;
        DealRules.Keep(_town.World, peace);
        Assert.True(_town.IsNews(NoticeKind.PeaceEnded));
        DealRules.Attacked(_town.World, 0, _town.City);
        Assert.True(_town.World.Has<Deal>(deal));
        Assert.False(_town.IsNews(NoticeKind.WeBrokeADeal));
        DealRules.End(_town.World, deal, 0);
        Assert.Equal(Stance.Open, _town.Feels.Stance);
    }

    [Fact]
    public void A_wrong_that_solved_itself_in_its_sleep_costs_nothing_more()
    {
        var house = _town.Guest(true);
        var entity = _town.World.Create();
        _town.World.Set(entity, new Grievance(_town.City, 0, GrievanceCause.Building, Zone.West, house.Id, SmallTown.At(78, 60), 40, Talks.Refused, 0, 2, true));
        _town.Agree(0, [DealPart.PeaceFor(Peaces.Season)]);
        Assert.True(Price(Peaces.Year) > 0);
        _town.World.Destroy(house);
        _town.World.Destroy(entity);
        Assert.Equal(0, Price(Peaces.Year));
    }

    // The season ends before the player has the price of a year.
    [Fact]
    public void A_year_settles_the_bad_words_also_after_a_season_that_is_over()
    {
        Relations.Remember(_town.World, _town.City, 0, RelationPart.Trust, RelationCause.Insult, -20, 100);
        var before = _town.Feels.Points(RelationCause.Insult);
        Assert.True(before < -5);
        _town.Agree(0, [DealPart.Peace]);
        Assert.InRange(_town.Feels.Points(RelationCause.Insult), before / 2 - 1, before / 2 + 1);
    }

    [Fact]
    public void Three_years_end_after_three_years()
    {
        _town.Agree(0, [DealPart.PeaceFor(Peaces.ThreeYears)]);
        Assert.Equal(_town.World.Now + (3L * Calendar.TicksPerYear), _town.World.All<Promise>().Single().Component.Due);
    }
}
