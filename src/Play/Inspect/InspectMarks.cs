using Terra.Sim.Actions;

namespace Terra.Play.Inspect;

/// <summary>A kind of shape in the world. The last three come from the places of the model and of the ground, which only the screen has.</summary>
public enum InspectMark : byte
{
    Solid,
    Door,
    Cells,
    Way,
    Work,
    Goods,
    Raised,
}

/// <param name="Mark">The kind of shape.</param>
/// <param name="Color">The color as the legend says it.</param>
/// <param name="Hex">The same color for the screen.</param>
/// <param name="Meaning">What the shape says, in short English.</param>
public sealed record InspectMarkRow(InspectMark Mark, string Color, string Hex, string Meaning);

public static class InspectMarks
{
    /// <summary>One row for each mark, in the order of <see cref="InspectMark"/>.</summary>
    public static IReadOnlyList<InspectMarkRow> All { get; } =
    [
        new(InspectMark.Solid, "red", "ff3b30", InspectLines.Line($"stops a led body: its middle stays {Stride.SolidAir / 1000.0:F1} m from a part, and out of a circle (no mark for deep water)")),
        new(InspectMark.Door, "green", "34e05a", "door, from the cell before it to the cell inside"),
        new(InspectMark.Cells, "blue", "4aa8ff", "cells of a building"),
        new(InspectMark.Way, "white", "ffffff", "way of a walker, as the rules know it now"),
        new(InspectMark.Work, "yellow", "ffe14a", "place of work"),
        new(InspectMark.Goods, "orange", "ff9a2e", "place of goods"),
        new(InspectMark.Raised, "pink", "ff7ad9", "raised ground: its top edge and its foot"),
    ];

    public static InspectMarkRow Of(InspectMark mark) => All[(int)mark];
}
