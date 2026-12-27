using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// A word has a price only when somebody pays it, and nobody sells the same thing twice.
public sealed class PriceTests
{
    private const int Day = DealTown.Day;

    private static DealParts Parts(params DealPart[] parts) => new(parts);

    private static Entity Wrong(DealTown town, int points)
    {
        var entity = town.World.Create();
        town.World.Set(entity, new Grievance(town.City, 0, GrievanceCause.Violence, Zone.West, 0, SmallTown.At(70, 58), points, Talks.Refused, 0, 2));
        return entity;
    }

    [Fact]
    public void An_attack_ends_two_deals_with_a_peace()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Peace);
        Assert.False(DealRules.CanGive(town.World, town.City, 0, DealPart.Peace));
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Peace);
        Incidents.Report(town.World, town.City, 0, SmallTown.At(90, 58), false);
        Assert.Empty(town.World.All<Deal>());
        Assert.Equal(Stance.Closed, town.Feels.Stance);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_promise_to_pay_for_peace_settles_nothing_when_nobody_pays(bool isPaid)
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        var wrong = Wrong(town, 60);
        var deal = town.Agree(0, [DealPart.Goods(Good.Stone, 2)], DealPart.Peace);
        Assert.Equal((Stance.Open, Talks.Settled), (town.Feels.Stance, town.World.Get<Grievance>(wrong).Talks));
        if (isPaid)
        {
            town.Until(() => town.World.All<Promise>().All(item => item.Component.Part.Kind == DealKind.Peace), 3 * Day);
        }
        DealRules.End(town.World, deal, 0);
        var after = town.World.Get<Grievance>(wrong);
        Assert.Equal((isPaid, isPaid), (after.Talks == Talks.Settled, after.Points < 60));
        Assert.Equal(Stance.Closed, town.Feels.Stance);
    }

    // Who gives something small does not send the soldiers home. A peace does, and it keeps the whole wrong until somebody pays.
    [Theory]
    [InlineData(RaidStage.Plan, false)]
    [InlineData(RaidStage.Gather, true)]
    [InlineData(RaidStage.March, false)]
    [InlineData(RaidStage.March, true)]
    public void Only_a_deal_about_peace_ends_a_raid(RaidStage stage, bool hasPeace)
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        var wrong = Wrong(town, 60);
        town.World.Set(town.World.Create(), new Raid(town.City, 0, wrong.Id, stage, town.World.Now, 2));
        if (stage == RaidStage.March)
        {
            Wars.Begin(town.World, town.City, 0);
        }
        var deal = town.Agree(0, [DealPart.Goods(Good.Stone, 2)], hasPeace ? [DealPart.Peace] : []);
        Assert.Equal(!hasPeace, Raids.Of(town.World, town.City, 0) != null);
        Assert.Equal(!hasPeace && stage == RaidStage.March, Wars.IsOn(town.World, 0, town.City));
        if (hasPeace)
        {
            DealRules.End(town.World, deal, 0);
            Assert.Equal(60, town.World.Get<Grievance>(wrong).Points);
        }
    }

    [Fact]
    public void A_neighbor_counts_all_that_it_promises_for_one_good()
    {
        var town = new DealTown();
        bool Can(params DealPart[] gives) => DealJudge.Of(town.World, town.City, 0, Parts(gives), DealParts.None).Why != Objection.WeCannot;
        var most = Enumerable.Range(1, DealPart.MostLoads).Last(loads => Can(DealPart.Goods(Good.Stone, loads)));

        // A tribute comes three times, and it comes from the same store as the other goods.
        Assert.False(Can(DealPart.Tribute(Good.Stone, (most / 3) + 1)));
        Assert.True(Can(DealPart.Tribute(Good.Stone, 1)));
        Assert.False(Can(DealPart.Tribute(Good.Stone, 1), DealPart.Goods(Good.Stone, most - 2)));
        Assert.True(Can(DealPart.Tribute(Good.Stone, 1), DealPart.Goods(Good.Stone, most - 3)));

        // What it owes already is not free.
        town.Agree(town.City, [DealPart.Goods(Good.Stone, 2)]);
        Assert.False(Can(DealPart.Goods(Good.Stone, most - 1)));
        Assert.False(DealRules.CanGive(town.World, town.City, 0, DealPart.Goods(Good.Stone, 12)) && town.Town.Stored(town.Theirs, Good.Stone) < 14 * Market.Most(Good.Stone));
    }

    // The mayor builds with wood. It must not build with the wood of the others.
    [Theory]
    [InlineData(8, 0)]
    [InlineData(4, 2)]
    [InlineData(0, 4)]
    public void A_neighbor_keeps_each_deal_that_it_agrees_to(int once, int eachSeason)
    {
        var town = new DealTown(theirs: [(Good.Wood, 70), (Good.Bread, 90), (Good.Stone, 60)]);
        DealPart[] gives = [.. once > 0 ? [DealPart.Goods(Good.Wood, once)] : Array.Empty<DealPart>(), .. eachSeason > 0 ? [DealPart.Tribute(Good.Wood, eachSeason)] : Array.Empty<DealPart>()];
        Assert.NotEqual(Objection.WeCannot, DealJudge.Of(town.World, town.City, 0, Parts(gives), DealParts.None).Why);
        town.Agree(town.City, gives);
        town.Until(() => town.World.All<Deal>().Count == 0, 10 * Day);
        Assert.True(town.IsNews(NoticeKind.DealDone));
        Assert.False(town.IsNews(NoticeKind.TheyBrokeADeal));
    }

    [Fact]
    public void Nobody_sells_the_same_thing_twice()
    {
        var town = new DealTown();
        town.Run(1);
        var house = town.Guest(true);
        var piece = DealRules.Lessons(town.World, town.City, 0).First();
        DealPart[] parts = [DealPart.Land(house.Id), DealPart.Teach(piece)];
        Assert.All(parts, part => Assert.True(DealRules.CanGive(town.World, town.City, 0, part)));
        town.Agree(town.City, parts);
        Assert.All(parts, part => Assert.False(DealRules.CanGive(town.World, town.City, 0, part)));
    }

    [Fact]
    public void An_attack_that_nobody_saw_breaks_no_word()
    {
        var town = new DealTown();
        Sights.Begin(town.World, new Vision(true, true));
        town.Agree(0, [DealPart.Peace]);
        Incidents.Report(town.World, town.City, 0, SmallTown.At(55, 100), false);
        Assert.Single(town.World.All<Deal>());
        Incidents.Report(town.World, town.City, 0, SmallTown.At(90, 56), false);
        Assert.Empty(town.World.All<Deal>());
    }

    // One part fails and nobody is guilty. Then the player hears it, and nobody praises both cities later.
    [Fact]
    public void A_part_that_nobody_can_keep_is_news_and_no_praise()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.Peace);
        DealRules.Forget(town.World, town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods).Entity);
        Assert.True(town.IsNews(NoticeKind.PartLapsed));
        Assert.Single(town.World.All<Deal>());
        town.Run(Day * 9 / 2);
        Assert.Empty(town.World.All<Deal>());
        Assert.False(town.IsNews(NoticeKind.DealDone));
        Assert.Equal(0, town.Feels.Points(RelationCause.KeptDeal));
    }
}
