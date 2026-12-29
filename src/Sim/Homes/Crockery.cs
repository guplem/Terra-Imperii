using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Sim.Homes;

/// <summary>
/// The pot that a family uses each day. It breaks after a year, and then the family gets another one. It is a component of
/// the home. A pot in a store only stands there, so it stays whole.
/// </summary>
/// <param name="Until">The tick when it breaks.</param>
public sealed record Crockery(long Until)
{
    public const int Lasts = Calendar.TicksPerYear;

    /// <summary>A new pot begins its year, and an old one breaks.</summary>
    internal static void Use(World world, Entity home)
    {
        var isThere = world.TryGet<Stock>(home, out var stock) && stock.Held[Good.Pot] > 0;
        if (!world.TryGet<Crockery>(home, out var crockery))
        {
            if (isThere)
            {
                world.Set(home, new Crockery(world.Now + Lasts));
            }
        }
        else if (!isThere)
        {
            world.Remove<Crockery>(home);
        }
        else if (crockery.Until <= world.Now)
        {
            Storage.Change(world, home, Good.Pot, -1);
            GoodsLog.Use(world, Ownership.Of(world, home), Good.Pot, 1);
            world.Remove<Crockery>(home);
        }
    }
}
