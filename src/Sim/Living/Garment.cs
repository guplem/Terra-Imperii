using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Living;

/// <summary>
/// The warm clothes on the body of a person. They help outside in winter, and never replace the fire at home. A person
/// without them lives as before, so nobody dies because a city has no sheep.
/// </summary>
/// <param name="Until">The tick when they are worn out.</param>
public sealed record Garment(long Until)
{
    public const int Lasts = 2 * Calendar.TicksPerYear;

    /// <summary>A person in warm clothes works for this time after the winter sunset.</summary>
    internal const int LongerDay = Calendar.TicksPerDay / 10;

    /// <summary>The people of the city who will have no warm clothes at the end of this year. The mother keeps a baby warm.</summary>
    public static int Missing(World world, int city) =>
        Ownership.All<Needs>(world, city).Count(item => IsMissing(world, item.Entity));

    /// <summary>This person will have none at the end of the year.</summary>
    internal static bool IsMissing(World world, Entity person)
    {
        var end = ((world.Now / Calendar.TicksPerYear) + 1) * Calendar.TicksPerYear;
        return Wears(world, person) && !world.Has<Leaving>(person) && !(world.TryGet<Garment>(person, out var garment) && garment.Until >= end);
    }

    public static bool Wears(World world, Entity person) => Body.Age(world.Get<Citizen>(person), world.Now) >= NeedSystem.InfantAge;

    /// <summary>They are warm, and the person still enjoys them.</summary>
    public static bool IsNew(World world, Entity person) => world.TryGet<Garment>(person, out var garment) && garment.Until - world.Now > Lasts - Calendar.TicksPerYear;

    public static bool IsWarm(World world, Entity person) => world.TryGet<Garment>(person, out var garment) && garment.Until > world.Now;
}
