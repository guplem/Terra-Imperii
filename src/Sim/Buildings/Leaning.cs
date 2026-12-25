using Terra.Sim.Core;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Buildings;

/// <summary>
/// The people who build without a ruler: the first village and the computer cities. Their houses lean a little, because a
/// village in a perfect grid looks artificial.
/// </summary>
internal static class Leaning
{
    internal const int Most = 9;
    private static readonly FixedNoise Chance = new(324);

    /// <summary>
    /// The same building, some degrees off the grid. It never closes another cell than before, so it costs no ground and no
    /// way. The angle comes only from the place. A long building leans less, and a building that finds no such angle stays.
    /// </summary>
    public static Building Of(World world, Building straight, int city)
    {
        if (straight.Slant != null || straight.Kind.Open || straight.Kind.Digs != Goods.Good.None)
        {
            return straight;
        }
        var chance = Chance.Hash(0, straight.Column, straight.Row);
        var side = (chance & 1) == 0 ? 1 : -1;
        for (var lean = Most - (int)((chance >> 8) % 4); lean > 0; lean--)
        {
            var place = straight.StandAt(straight.Middle, ((straight.Turn * 90) + (side * lean) + 360) % 360);
            if (place.Cells().All(straight.Covers))
            {
                return Placement.Check(world, place, city) == Refusal.None ? place : straight;
            }
        }
        return straight;
    }
}
