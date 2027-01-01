using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Deals;
using Xunit;

namespace Terra.Play.Tests;

// The row of a good that we lack sends the player to a neighbor who has it.
public sealed class GoodAskTests
{
    [Theory]
    [InlineData("en", 200, "Ask Caere for grain")]
    [InlineData("es", 200, "Pedir grano a Caere")]
    [InlineData("en", 0, null)]
    public void The_row_offers_the_neighbor_only_when_it_has_the_good(string language, int grain, string? words)
    {
        var texts = Texts.Load(language);
        var deals = new DealTown([(Good.Bread, 8)], [(Good.Bread, 90), (Good.Grain, grain)]);
        deals.World.Set(new Entity(deals.City), deals.World.Get<City>(new(deals.City)) with { Name = "Caere" });
        var mill = deals.Town.Building(BuildingType.Mill, 10, 20);
        LackWords.Now(deals.World);
        deals.Town.Run(90 * World.TicksPerSecond);
        var row = Assert.Single(LackWords.Notices(deals.World, texts), notice => notice.Id == "lack:Grain");
        var step = NextSteps.Of(deals.World, texts, [row], mill.Id);
        Assert.Equal(words, step?.Text);
        Assert.Equal(words is not null, row.Text.Contains("Caere", StringComparison.Ordinal));
        if (step is null)
        {
            return;
        }

        // The click opens a new deal with the good in it, and a second click adds nothing.
        var draft = new DealDraft(step.City);
        GoodAsk.Fill(draft, step.Good);
        GoodAsk.Fill(draft, step.Good);
        Assert.Equal((Good.Grain, 3), (draft.Gets.Items.Single().Load.Good, draft.Gets.Items.Single().Loads));

        // Who asked already, or stands before closed doors, gets no such advice.
        deals.World.Set(deals.World.Create(), new Terra.Sim.Deals.Deal(0, deals.City, DealParts.None, draft.Gets, DealState.Refused, 0));
        Assert.Null(Assert.Single(LackWords.Notices(deals.World, texts), notice => notice.Id == "lack:Grain").Way);
    }
}
