using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// The deals bring few messengers, also when a neighbor needs something and has something else to say.
public sealed class CalmTests
{
    private const int FourDays = Calendar.FourDays;

    [Theory, Trait("Time", "Long")]
    [InlineData(70, 0, Choice.Accept)]
    [InlineData(70, 0, Choice.Refuse)]
    [InlineData(-5, 60, Choice.Accept)]
    [InlineData(-5, 60, Choice.Refuse)]
    [InlineData(0, 0, Choice.Accept)]
    public void One_neighbor_proposes_one_thing_in_four_days_and_never_sends_a_messenger_each_day(int trust, int fear, Choice answer)
    {
        var (with, free, proposals) = Messengers(trust, fear, answer, true);
        var (without, calm, none) = Messengers(trust, fear, answer, false);
        Assert.Equal((0, trust == 0 ? 0 : 1), (none, proposals));
        // All that has no cause comes at most one time in 40 minutes.
        Assert.True(Math.Max(with, without) <= 3 && with <= without && Math.Max(free, calm) <= 2, $"{with} messengers with proposals, and {without} without them. Without a cause: {free} and {calm}.");
    }

    private static (int All, int Free, int Proposals) Messengers(int trust, int fear, Choice answer, bool hasDeals)
    {
        var town = new DealTown();
        Relations.Change(town.World, town.City, 0, relation => relation with { NextOffer = 0, NextAsk = 0, NextPresent = 0 });
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, trust, FourDays * 9);
        Relations.Remember(town.World, town.City, 0, RelationPart.Fear, RelationCause.Welcome, fear, FourDays * 9);
        if (!hasDeals)
        {
            // The neighbor believes that it proposed something a moment ago.
            town.World.Set(town.World.Create(), new LastProposal(town.City, 0, FourDays * 9));
        }
        town.Town.YearLater();
        var (all, free, proposals) = (0, 0, 0);
        for (var i = 0; i < FourDays / 20; i++)
        {
            town.Run(20);
            foreach (var (person, journey) in town.World.All<Journey>())
            {
                if (journey is { Host: 0, Stage: Stage.Wait, Answer: Choice.None, Choices.Count: > 0 })
                {
                    all++;
                    free += NeedOffers.IsNeed(journey) || journey.Purpose is Purpose.AskForFood or Purpose.AskForWood ? 0 : 1;
                    proposals += journey.Purpose == Purpose.Propose && !NeedOffers.IsNeed(journey) ? 1 : 0;
                    town.Town.Order(new AnswerMessenger(person.Id, answer == Choice.Accept ? journey.Choices[0] : journey.Choices[^1]));
                    town.Run(1);
                }
            }
        }
        return (all, free, proposals);
    }
}
