using Godot;
using Terra.Game.Buildings;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>`ArchStones` knows the place of each stone without the model, so both must say the same.</summary>
public sealed class ArchStoneTests
{
    private static readonly Glb Model = new("stone-bridge");

    // Two ramps of 4 m and three arches of 6 m.
    private static readonly DeckWork Work = new(new(BuildingType.StoneBridge, 10, 10, 1) { Length = 13 });

    public static TheoryData<string[], DeckPart, int> Pieces => new()
    {
        { ["Abutment"], DeckPart.Abutment, 0 },
        { ["RampWall"], DeckPart.Wall, 0 },
        { ["RampBand"], DeckPart.Band, 0 },
        { ["RampFill"], DeckPart.Fill, 0 },
        { ["RampRoad"], DeckPart.Paving, 0 },
        { ["RampRail"], DeckPart.Parapet, 0 },
        { ["Heads"], DeckPart.Head, 0 },
        { ["Pier1"], DeckPart.Pier, 1 },
        { ["Pier2"], DeckPart.Pier, 2 },
        { ["Arch1"], DeckPart.Ring, 1 },
        { ["Arch2"], DeckPart.Ring, 2 },
        { ["Wall1", "FirstTooth"], DeckPart.Wall, 1 },
        { ["Wall2", "Tooth"], DeckPart.Wall, 2 },
        { ["Wall1", "Tooth", "LastTooth"], DeckPart.Wall, 3 },
        { ["Band"], DeckPart.Band, 1 },
        { ["Fill"], DeckPart.Fill, 1 },
        { ["Road1"], DeckPart.Paving, 1 },
        { ["Road2"], DeckPart.Paving, 2 },
        { ["Rail1"], DeckPart.Parapet, 1 },
        { ["Rail2"], DeckPart.Parapet, 2 },
    };

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Each_stone_of_the_model_has_its_place_in_the_plan(string[] names, DeckPart part, int span)
    {
        var plan = ArchStones.Of(Work, part, span).ToDictionary(stone => stone.Item.Number);
        var made = names.SelectMany(name => Stones.Of([.. Model.Triangles(name).SelectMany(triangle => triangle)])).ToArray();
        var numbers = made.Select(stone => ArchStones.NumberAt(part, new(stone.X, stone.Y, stone.Z))).ToArray();
        Assert.Equal(plan.Keys.Order(), numbers.Distinct().Order());

        // Only the top of a pillar has two pieces.
        Assert.True(part == DeckPart.Head || numbers.Distinct().Count() == numbers.Length, string.Join(' ', numbers.GroupBy(n => n).Where(n => n.Count() > 1).Select(n => n.Key)));
        var start = part is DeckPart.Pier or DeckPart.Abutment ? Work.Ends[span + 1] : Work.Ends[span];
        foreach (var (stone, number) in made.Zip(numbers))
        {
            var middle = plan[number].Middle - new System.Numerics.Vector3(0, 0, start);
            Assert.True(new Vector3(middle.X, middle.Y, middle.Z).DistanceTo(stone) < 0.45f, $"{part} {number}: {middle} and {stone}");
        }
    }
}
