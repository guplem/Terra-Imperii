using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Herding;

/// <summary>
/// The sheep of a sheepfold. It is a component of the building. The rules know only the middle of the flock, and the
/// screen gives each sheep its own place around it.
/// </summary>
/// <param name="Count">The number of sheep.</param>
/// <param name="At">The middle of the flock. At home, it is the middle of the sheepfold.</param>
/// <param name="Fleece">The wool on the sheep, from 0 to <see cref="Flocks.FullFleece"/>.</param>
/// <param name="DrankAt">The tick of the last water.</param>
/// <param name="ShornIn">The year of the last wool.</param>
/// <param name="Shorn">The sheep that gave wool in that year.</param>
/// <param name="Stop">The place where the shepherd leads them now, or null.</param>
/// <param name="Until">The tick when they go to another place.</param>
public sealed record Flock(int Count, Position At, int Fleece, long DrankAt, int ShornIn, int Shorn, Position? Stop = null, long Until = 0);

/// <summary>What sheep do and give.</summary>
public static class Flocks
{
    /// <summary>The sheep of one sheepfold. Their wool dresses about 60 people, because clothes hold two years.</summary>
    public static readonly int Sheep = HerdKinds.Of(HerdType.Sheep).Most;
    public const int WoolOfASheep = 3;

    /// <summary>The ticks on good grass for all the wool. It is about two days, so one bad day costs nothing.</summary>
    public const int FullFleece = Calendar.TicksPerDay * 5 / 6;

    /// <summary>The sheep hear the shepherd from this distance, in millimetres.</summary>
    public const int Call = 20_000;

    /// <summary>The shepherd looks at the flock for this time, and then thinks again.</summary>
    internal const int WatchTicks = 100;

    // The way home takes time, and in the dark nobody is outside.
    private const int HomeTime = Clock.NightStart - 700;

    /// <summary>Grass grows and there is light.</summary>
    public static bool IsTimeToGraze(long now) => !Clock.IsWinter(now) && Clock.TimeOfDay(now) < HomeTime;

    public static bool IsHome(World world, Entity fold) =>
        world.TryGet<Flock>(fold, out var flock) && flock.At == world.Get<Building>(fold).Middle;

    /// <summary>The sheep that can give wool now. Each one gives it once in a year, in spring.</summary>
    public static int ToShear(Flock flock, long now) =>
        Clock.SeasonOf(now) != Season.Spring || flock.Fleece == 0 ? 0 : flock.ShornIn == Year(now) ? flock.Count - flock.Shorn : flock.Count;

    /// <summary>The wool that this flock gives in the next spring, or in this one.</summary>
    public static int Wool(Flock flock) => flock.Count * WoolOfASheep * flock.Fleece / FullFleece;

    /// <summary>
    /// A day and a half without water: the wool grows at half of the pace. In winter the sheep eat snow and hay.
    /// </summary>
    public static bool IsThirsty(World world, Flock flock) => Clock.WarmTicks(world.Now) - Clock.WarmTicks(Math.Max(0, flock.DrankAt)) - Math.Min(0, flock.DrankAt) > Calendar.TicksPerDay * 3 / 2;

    /// <summary>The shepherd waits at home, because no free grass is near.</summary>
    public static bool HasNoGrass(World world, Entity fold) =>
        IsTimeToGraze(world.Now) && IsHome(world, fold) && !CanShear(world, fold)
        && HireSystem.Workers(world, fold).Any(worker => world.TryGet<Doing>(worker, out var doing) && doing.Act == Act.Wait(Pastures.Pause));

    internal static bool CanShear(World world, Entity fold) => IsHome(world, fold) && ToShear(world.Get<Flock>(fold), world.Now) > 0;

    /// <summary>A sheep loses its wool. The answer is the number of bundles.</summary>
    internal static int Shear(World world, Entity fold)
    {
        var flock = world.Get<Flock>(fold);
        var done = flock.Count - ToShear(flock, world.Now);
        // All sheep together give the wool of the flock, also when it is not a whole number for each of them.
        var made = (Wool(flock) * (done + 1) / flock.Count) - (Wool(flock) * done / flock.Count);
        world.Set(fold, flock with { ShornIn = Year(world.Now), Shorn = done + 1, Fleece = done + 1 == flock.Count ? 0 : flock.Fleece });
        return made;
    }

    /// <summary>The flock should be on the grass, or it is not home yet. Nobody leads the sheep of a fold that goes away.</summary>
    internal static bool NeedsShepherd(World world, Entity fold) =>
        world.Has<Flock>(fold) && Storage.IsReady(world, fold) && (IsTimeToGraze(world.Now) || !IsHome(world, fold));

    internal static Refusal CheckHerd(World world, Entity person, Entity fold, Position at) =>
        !world.TryGet<Flock>(fold, out var flock) ? Refusal.WrongPlace
        : Ownership.Of(world, fold) != Ownership.Of(world, person) ? Refusal.NotOurs
        : !Storage.IsReady(world, fold) || IsHome(world, fold) || !IsTimeToGraze(world.Now) ? Refusal.NotReady
        : Reach.Near(at, flock.At, Call) ? Refusal.None : Refusal.TooFar;

    internal static int Year(long now) => (int)(now / Calendar.TicksPerYear);
}
