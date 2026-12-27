using Godot;
using Terra.Play.Cities;
using Terra.Sim.Cities;
using static Terra.Game.People.LookParts;

namespace Terra.Game.People;

/// <summary>
/// The colors that the people of a neighbor wear. They follow the flag of the city, and the cut of the clothes stays the
/// one of its people. The colors of our own people stay warm, so nobody takes a guest for one of ours.
/// </summary>
/// <param name="Cloth">The clothes.</param>
/// <param name="Trims">The borders of the clothes. The first one is light and the second one is dark.</param>
/// <param name="HeadCloths">A veil or the cloth of the hair. In white it looks like the hair of an old person.</param>
public sealed record Livery(Color[] Cloth, Color[] Trims, Color[] HeadCloths)
{
    private static readonly Livery[] s_all =
    [
        // Blue and green water, with white edges.
        new(
            Colors("2F5F96", "3C74AE", "4F8CC4", "2C7A86", "3F9490", "6FA3C8", "8DBBD6"),
            Colors("F2EAD6", "1F3F6B", "C9DCE8", "245A66"), Colors("1F3F6B", "9FC3DA", "245A66")),

        // Leaves.
        new(
            Colors("4F8A34", "5F9A3A", "76AC4C", "3F7440", "8DBB62", "6B8F3A", "A9CB82"),
            Colors("F2EAD6", "2C4F22", "DCE8C4", "3B5A2A"), Colors("2C4F22", "B4D08E", "3B5A2A")),

        // Dark wool, with light edges.
        new(
            Colors("3D414E", "4B5060", "5A6072", "343843", "6B7183", "474A52", "7E8496"),
            Colors("F2EAD6", "23252D", "D3D7E2", "2C2F3A"), Colors("23252D", "AEB4C6", "2C2F3A")),

        // Plums and grapes.
        new(
            Colors("7C3A84", "8A3F8F", "9E57A4", "6A3478", "B277B6", "834C93", "C79ACB"),
            Colors("F2EAD6", "43204A", "E6D3E8", "532A5C"), Colors("43204A", "CDA6D1", "532A5C")),

        // The sea near a white beach.
        new(
            Colors("1F9EA3", "35AEB0", "56BFBE", "178A93", "7FD0CB", "2A939B", "A2DED8"),
            Colors("F2EAD6", "0E565C", "D2F0EC", "14666B"), Colors("0E565C", "A5DDD8", "14666B")),
    ];

    /// <summary>How many there are: one for each flag.</summary>
    public static int Count => s_all.Length;

    /// <summary>The livery of a neighbor by its place in the list of a new game.</summary>
    public static Livery Of(int place) => s_all[place % s_all.Length];

    /// <summary>The livery of the city of a person, or null for one of ours and for a traveller with no city.</summary>
    public static Livery? Of(Sim.Core.World world, int person) =>
        world.IsOfNeighbor(person) ? Of(CityFlag.PlaceOf(world, Ownership.Of(world, new(person)))) : null;
}
