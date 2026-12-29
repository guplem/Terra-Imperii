using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class ChangeAnswerTests
{
    // The card of the farmhouse asked for a place beside the field in each picture.
    [Fact]
    public void An_answer_stays_for_a_moment_and_a_new_site_changes_it_at_once()
    {
        var town = new SmallTown();
        town.Know(BuildingType.Farm);
        var chest = Construction.Found(town.World, new(BuildingType.FieldChest, 30, 30, 0), true);
        Farms.AddField(town.World, chest, Farms.Suggest(town.World, town.World.Get<Building>(chest), 40));
        var answers = new ChangeAnswers();
        var first = answers.Of(town.World, [chest.Id], BuildingType.Farm);
        Assert.Equal([chest.Id], first.Fits);
        Assert.Same(first, answers.Of(town.World, [chest.Id], BuildingType.Farm));
        OrderSystem.Give(town.World, new Replace(chest.Id, BuildingType.Farm));
        town.Run(1);
        Assert.Empty(answers.Of(town.World, [chest.Id], BuildingType.Farm).Fits);
    }
}
