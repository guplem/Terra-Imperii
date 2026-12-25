using Terra.Game.Buildings;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

public sealed class DoorTests
{
    // In millimetres. A body needs so much air in the narrowest door.
    private const int Air = 60;

    // The people of a slanted building go through its true door, and the rules know no model.
    [Fact]
    public void The_rules_know_the_door_of_each_model()
    {
        List<string> wrong = [];
        foreach (var builders in (Civilization[])[Civilization.Rome, Civilization.Egypt])
        {
            foreach (var type in PeopleKinds.Of(builders).Buildings.Where(type => !BuildingKinds.IsOpen(type)))
            {
                var model = new Glb(ModelNames.Of(type, builders));
                var fit = BuildingModel.Fitted(type, builders, model.Box("Body"), model.Box("Roof"), model.Markers);
                var aside = (int)MathF.Round((fit * model.Markers["Door"].Origin).X * 100) * 10;
                if (Math.Abs(aside - new Building(type, 0, 0, 0) { Builders = builders }.DoorAside) > Air)
                {
                    wrong.Add($"[(BuildingType.{type}, Civilization.{builders})] = {aside},");
                }
            }
        }
        Assert.True(wrong.Count == 0, "Write these numbers in Doors.cs:\n" + string.Join('\n', wrong));
    }
}
