using Terra.Sim.Core;
using Terra.Sim.Homes;

namespace Terra.Sim.Buildings;

/// <summary>
/// The buildings that will stand in the place of others. The old ones still stand, and the new ones are often larger. So their
/// ground is not free, or a home would go away for a house that has no place.
/// </summary>
internal static class ComingGround
{
    /// <param name="world">The world.</param>
    /// <param name="instead">The building that asks for itself, or nothing.</param>
    public static IEnumerable<(Entity Old, Building Next)> All(World world, Entity instead = default)
    {
        foreach (var (old, change) in world.All<HomeChange>())
        {
            if (old != instead)
            {
                yield return (old, change.Next);
            }
        }
        foreach (var (old, demolition) in world.All<Demolition>())
        {
            if (old != instead && demolition.Next is { } next)
            {
                yield return (old, next);
            }
        }
    }
}
