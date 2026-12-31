using System.Text;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

public sealed class SolidTests
{
    // The rules know no model, and a led body must stop at what the player sees.
    [Fact]
    public void The_rules_know_the_solid_parts_of_each_model()
    {
        var file = FileOfRows();
        var rows = Rows();
        if (Environment.GetEnvironmentVariable("TERRA_WRITE_SOLIDS") == "1")
        {
            File.WriteAllText(file, rows);
        }
        Assert.True(File.ReadAllText(file).ReplaceLineEndings("\n") == rows, "A model has other solid parts now. Run: bun run solids");
    }

    private static string FileOfRows()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Terra.Game.sln")))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The project is not above the test.");
        }
        return Path.Combine(folder.FullName, "src", "Sim", "Buildings", "SolidRows.cs");
    }

    private static string Rows()
    {
        var text = new StringBuilder("""
            using Terra.Sim.Civilizations;

            namespace Terra.Sim.Buildings;

            /// <summary>
            /// The solid parts of each model, for <see cref="Solids"/>. `bun run solids` writes this file, so never change it by hand.
            /// Four numbers are one box: its left side, its back, its right side and its front. They count squares of 20 centimetres
            /// from the left corner at the back of the building.
            /// </summary>
            internal static class SolidRows
            {
                public static readonly Dictionary<(BuildingType, Civilization), short[]> All = new()
                {

            """.ReplaceLineEndings("\n"));
        foreach (var builders in Enum.GetValues<Civilization>())
        {
            foreach (var type in PeopleKinds.Of(builders).Buildings.Where(type => !BuildingKinds.IsOpen(type)))
            {
                var boxes = new SolidPlan(type, builders).Boxes().Select(box => $"{box.Left}, {box.Back}, {box.Right}, {box.Front}");
                text.Append($"        [(BuildingType.{type}, Civilization.{builders})] = [{string.Join(", ", boxes)}],\n");
            }
        }
        return text.Append("    };\n}\n").ToString();
    }
}
