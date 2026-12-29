using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// The game of format 44 wrote old-deal.terra. In it, stone goes for a peace, a messenger is out with one more offer, and the neighbor named
// its price for a peace before. Some wood goes for nothing, and its carriers have their order. A gift of the old kind waits, and another one was
// refused.
public sealed class OldDealTests
{
    [Fact]
    public void An_old_deal_goes_on_with_a_peace_of_one_year()
    {
        var world = SaveFile.Read(File.ReadAllBytes(Path.Combine(SaveTests.Here(), "old-deal.terra")), GameRules.Systems());
        var peace = Assert.Single(world.All<Promise>(), item => item.Component.Part.Kind == DealKind.Peace).Component;
        Assert.Equal(DealPart.Peace, peace.Part);
        Assert.All(world.All<Promise>().Where(item => item.Component.Part.Kind == DealKind.Goods), item => Assert.Equal(0, item.Component.Part.Seasons));

        // Before, the answer was their price. That is an offer of their own now, so nobody reads it as ours.
        Assert.DoesNotContain(world.All<DealReply>(), item => item.Component.Why != Objection.None);
        // Only the people of a square fetch and bring what the deals say. Until the player builds one, the deals wait and nobody is to blame.
        Neighbors.AddSquares(world);
        for (var i = 0; world.All<Promise>().Any(item => item.Component.Part.Kind == DealKind.Goods); i++)
        {
            Assert.True(i < 12 * DealTown.Day);
            if (i % 200 == 0)
            {
                foreach (var (person, _) in world.All<Needs>())
                {
                    world.Set(person, Needs.Fresh);
                }
            }
            world.Tick();
        }
        Assert.DoesNotContain(world.All<Notice>(), item => item.Component.Kind is NoticeKind.WeBrokeADeal or NoticeKind.PartLapsed);
        Assert.Contains(world.All<DealReply>(), item => item.Component.Gives.Items is [{ Load.Good: Good.Bread }]);
    }

    [Fact]
    public void Our_own_people_bring_the_old_presents_and_nobody_goes_two_times()
    {
        var world = SaveFile.Read(File.ReadAllBytes(Path.Combine(SaveTests.Here(), "old-deal.terra")), GameRules.Systems());
        var wood = Assert.Single(world.All<Promise>(), item => item.Component.Part.Load.Good == Good.Wood).Entity;
        // Since the square, no agreement carries a promise: who gets the goods fetches them.
        Assert.DoesNotContain(world.All<Agreement>(), item => world.Has<Promise>(new(item.Component.Reason)));
        Assert.Empty(world.All<PendingOrder>());
        Assert.Empty(world.All<RefusedOrder>());
    }

    // The game of format 47 wrote old-delivery.terra. A carrier of the neighbor walks home after the first of three loads of stone, and another one is there with the second. The old
    // rules counted a load only at home.
    [Fact]
    public void A_load_that_came_before_the_square_does_not_come_again()
    {
        var world = SaveFile.Read(File.ReadAllBytes(Path.Combine(SaveTests.Here(), "old-delivery.terra")), GameRules.Systems());
        var stone = Assert.Single(world.All<Promise>(), item => item.Component.Part.Load.Good == Good.Stone).Component;
        Assert.Equal(2 * stone.Part.Load.Amount, stone.Missing);
        // Another one has our wood in the hands and goes on. Who still brought stone is free again.
        Assert.Equal((Purpose.Fetch, Good.Wood), (Assert.Single(world.All<Journey>()).Component.Purpose, world.All<Journey>()[0].Component.Gets.Good));
    }
}
