using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim.Swimming;

/// <summary>The clothes of this person are wet.</summary>
/// <param name="Until">The tick when they are dry. A fire makes it come sooner.</param>
/// <param name="IsWhole">The person swam. Else only the legs were in the water, and that matters little.</param>
public sealed record Wet(long Until, bool IsWhole);

/// <summary>What wet clothes do.</summary>
public static class WetRules
{
    /// <summary>After a swim, the clothes are dry in five hours of a warm day.</summary>
    internal const int WholeDries = Calendar.TicksPerDay / 5;
    internal const int LegsDry = WholeDries / 3;

    /// <summary>In winter, it takes this many times longer.</summary>
    internal const int WinterDries = 2;

    // The warmth that wet clothes take in one turn of the needs, in winter. A winter day outside takes 4 to 10.
    private const int Chill = 8;

    /// <summary>The water never takes more than this. Below it, the winter alone is the danger, as for everybody.</summary>
    private const int LeastWarmth = 300;

    public static bool IsSoaked(World world, Entity person) => world.TryGet<Wet>(person, out var wet) && wet.IsWhole;

    /// <summary>The body is at a fire that burns in the own home.</summary>
    internal static bool IsAtFire(World world, Entity person) => world.TryGet<Resident>(person, out var resident)
        && new Entity(resident.Home) is var home && Actions.Reach.Inside(world, world.Get<Position>(person), home) && Hearth.IsLit(world, home);

    /// <summary>The warmth after a turn, with what the wet clothes take.</summary>
    internal static int Warmth(World world, Entity person, int before, int after) =>
        after > LeastWarmth && after < before && IsSoaked(world, person) ? Math.Max(LeastWarmth, after - Chill) : after;
}

/// <summary>Makes the people wet who go through water, and dries them.</summary>
public sealed class WetSystem(Ways ways) : ISystem
{
    // Half a second. In this time, nobody crosses a cell.
    private const int Interval = 5;

    // In the water, the time to dry moves on in steps of this size, so the state does not change all the time.
    private const int Step = 50;

    // At the fire, the clothes dry this many times faster.
    private const int Fire = 5;

    public void Tick(World world)
    {
        foreach (var (person, _) in world.All<Citizen>())
        {
            if ((world.Now + person.Id) % Interval == 0)
            {
                Update(world, person);
            }
        }
    }

    private void Update(World world, Entity person)
    {
        var isWet = world.TryGet<Wet>(person, out var wet);
        if (IsWhole(world, world.Get<Position>(person)) is { } isWhole)
        {
            var dries = (isWhole ? WetRules.WholeDries : WetRules.LegsDry) * (Clock.IsWinter(world.Now) ? WetRules.WinterDries : 1);
            var until = world.Now + dries;
            if (!isWet || until >= wet.Until + Step || (isWhole && !wet.IsWhole))
            {
                world.Set(person, new Wet(Math.Max(until, isWet ? wet.Until : 0), isWhole || (isWet && wet.IsWhole)));
            }
            return;
        }
        if (!isWet)
        {
            return;
        }
        if (wet.Until <= world.Now)
        {
            world.Remove<Wet>(person);
        }
        else if (WetRules.IsAtFire(world, person))
        {
            world.Set(person, wet with { Until = wet.Until - (Interval * (Fire - 1)) });
        }
    }

    // The whole body is in the water, or only the legs. It is null on dry ground.
    private bool? IsWhole(World world, Position at)
    {
        var cell = Cell.Of(at);
        if (ways.IsDeep(world, cell))
        {
            return true;
        }
        var land = Placement.TheLand(world);
        var surface = land.SurfaceAt(cell);
        if (surface > land.HeightAt(at.X, at.Z) && !ways.HasFloor(world, cell))
        {
            return false;
        }

        // A road over a canal is a bridge, and the ways know it.
        return ways.Cost(world, cell) >= CostMap.Ditch && WaterPlaces.HasCanal(world, cell) ? false : null;
    }
}
