using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// The game of format 42 wrote old-trade.terra. In it, two carriers begin a trip of a daily trade, others fetch the goods of
// each season for a peace and for nothing, and a messenger of a third city brings the offer of a daily trade.
public sealed class OldTradeTests
{
    private const int Veii = 2;

    private static World Open() => SaveFile.Read(File.ReadAllBytes(Path.Combine(SaveTests.Here(), "old-trade.terra")), GameRules.Systems());

    private static int All(World world, Good good) => world.All<Stock>().Sum(item => item.Component.Held[good])
        + world.All<Pile>().Where(item => item.Component.Good == good).Sum(item => item.Component.Amount) + world.All<Hands>().Sum(item => item.Component.Holds(good));

    [Fact]
    public void What_repeated_ends_with_no_blame_and_the_peace_stays()
    {
        var world = Open();
        Assert.Empty(world.All<Agreement>());
        var peace = Assert.Single(world.All<Promise>()).Component;
        Assert.Equal((DealKind.Peace, Veii), (peace.Part.Kind, peace.Giver));
        Assert.Equal(peace.Deal, Assert.Single(world.All<Deal>()).Entity.Id);
        Assert.True(DealRules.HavePeace(world, Ownership.FirstCity, Veii));
        Assert.Empty(world.All<Grievance>());

        // It is the trust of the trade that both kept. The goods that were missing one time are forgiven.
        var feels = Relations.Of(world, Veii, Ownership.FirstCity);
        Assert.True(feels.Points(RelationCause.KeptDeal) > 6);
        Assert.Equal(feels.Points(RelationCause.KeptDeal), feels.Trust);
        Assert.InRange(feels.Trade, 0, 1);

        // The goods do not stop with no word.
        var news = Assert.Single(world.All<Notice>(), item => item.Component.Kind == NoticeKind.TradeStopped).Component;
        Assert.Equal((Veii, world.Get<City>(new(Veii)).Middle, true), (news.City, news.At, news.Until > world.Now));
    }

    [Fact]
    public void The_step_itself_moves_no_goods()
    {
        // The numbers of the old game, in stores, on the ground and in hands.
        var world = Open();
        Assert.Equal((104, 180, 335), (All(world, Good.Stone), All(world, Good.Wood), All(world, Good.Bread)));
    }

    [Fact]
    public void Everybody_on_the_way_goes_home_and_no_goods_disappear()
    {
        var world = Open();
        int[] walkers = [.. world.All<Journey>().Where(item => item.Component.Purpose == Purpose.Trade).Select(item => item.Entity.Id)];
        Assert.Equal(6, walkers.Length);
        var stone = All(world, Good.Stone);
        for (var i = 0; i < Calendar.TicksPerDay / 2; i++)
        {
            if (i % 200 == 0)
            {
                foreach (var (person, _) in world.All<Needs>())
                {
                    world.Set(person, Needs.Fresh);
                }
            }
            world.Tick();
        }
        Assert.All(walkers, person => Assert.False(world.Has<Journey>(new(person))));
        Assert.Equal(stone, All(world, Good.Stone));
        Assert.Empty(world.All<Grievance>());
        Assert.Single(world.All<Promise>());
    }
}
