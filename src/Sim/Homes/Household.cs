using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Homes;

/// <summary>The home of a person. A person without it has no home.</summary>
public sealed record Resident(int Home);

/// <summary>
/// The people of a home and what is near it. It is a component of the building, and an empty home has none.
/// </summary>
/// <param name="People">The number of people who live here.</param>
/// <param name="EatsGrain">This home asks for grain: the city has no bread, or gives this home its food for nothing.</param>
/// <param name="WaterMetres">The walk to a well or a river. It is <see cref="int.MaxValue"/> with no water.</param>
/// <param name="HasTemple">A temple is near.</param>
/// <param name="HasMarket">A market is near.</param>
public sealed record Household(int People, bool EatsGrain, int WaterMetres, bool HasTemple, bool HasMarket);

/// <summary>The fire of a home. The screen shows smoke while it burns.</summary>
/// <param name="LitUntil">The tick when the last log is gone.</param>
public sealed record Hearth(long LitUntil)
{
    /// <summary>One log burns for three hours of the day.</summary>
    public const int LogTicks = Calendar.TicksPerDay * 2 / 15;

    public static bool IsLit(World world, Entity home) =>
        world.TryGet<Hearth>(home, out var hearth) && hearth.LitUntil > world.Now;

    /// <summary>The fire burns, or there is wood for it.</summary>
    public static bool HasFuel(World world, Entity home) =>
        IsLit(world, home) || (world.TryGet<Stock>(home, out var stock) && stock.Held[Good.Wood] > 0);
}
