using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// The deals bring no more messengers than the city had before them.
public sealed class CalmTests
{
    private const int Year = Calendar.TicksPerYear;

    [Theory, Trait("Time", "Long")]
    [InlineData(70, 0, Choice.Accept)]
    [InlineData(70, 0, Choice.Refuse)]
    [InlineData(-5, 60, Choice.Accept)]
    [InlineData(-5, 60, Choice.Refuse)]
    [InlineData(0, 0, Choice.Accept)]
    public void A_year_with_one_neighbor_has_no_more_messengers_than_without_deals(int trust, int fear, Choice answer)
    {
        var (with, proposals) = Messengers(trust, fear, answer, true);
        var (without, none) = Messengers(trust, fear, answer, false);
        Assert.Equal((0, trust == 0 ? 0 : 1), (none, proposals));
        Assert.True(with <= without, $"{with} messengers with deals, and {without} without them.");
    }

    private static (int All, int Proposals) Messengers(int trust, int fear, Choice answer, bool hasDeals)
    {
        var town = new DealTown();
        Relations.Change(town.World, town.City, 0, relation => relation with { NextOffer = 0, NextAsk = 0, NextPresent = 0 });
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, trust, Year * 9);
        Relations.Remember(town.World, town.City, 0, RelationPart.Fear, RelationCause.Welcome, fear, Year * 9);
        if (!hasDeals)
        {
            // The neighbor believes that it proposed something a moment ago.
            town.World.Set(town.World.Create(), new LastProposal(town.City, 0, Year * 9));
        }
        var (all, proposals) = (0, 0);
        for (var i = 0; i < Year / 20; i++)
        {
            town.Run(20);
            foreach (var (person, journey) in town.World.All<Journey>())
            {
                if (journey is { Host: 0, Stage: Stage.Wait, Answer: Choice.None, Choices.Count: > 0 })
                {
                    all++;
                    proposals += journey.Purpose == Purpose.Propose ? 1 : 0;
                    town.Town.Order(new AnswerMessenger(person.Id, answer == Choice.Accept ? journey.Choices[0] : journey.Choices[^1]));
                    town.Run(1);
                }
            }
        }
        return (all, proposals);
    }
}
