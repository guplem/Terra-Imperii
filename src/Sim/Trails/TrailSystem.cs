using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.History;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Trails;

/// <summary>
/// The feet of the people wear the grass, and the grass grows back. It looks at the walkers once in a second, which is
/// about the time that a cell takes, and the patches heal in turns.
/// </summary>
public sealed class TrailSystem(Ways ways) : ISystem
{
    private const int Look = World.TicksPerSecond;
    private const int Moment = 7;

    /// <summary>What one look at a walker adds to the cell.</summary>
    internal const int Step = 26;

    // Each patch heals once in this number of looks: once in a minute.
    private const int Turns = 60;

    // One part of this is gone after each turn. So the wear stays low where few people walk, however long they do it,
    // and a path that nobody uses is grass again after about 40 minutes.
    private const int Part = 14;

    public void Tick(World world)
    {
        if (world.Now % Look != Moment)
        {
            return;
        }
        var patches = WornGround.Of(world).Patches;
        var old = patches.ToDictionary(patch => patch.Number, patch => patch.Wear);
        var turn = world.Now / Look % Turns;
        var changed = patches.Where(patch => patch.Number % Turns == turn).ToDictionary(patch => patch.Number, Healed);
        foreach (var (person, doing) in world.All<Doing>())
        {
            if (doing.Act.Deed is not (Deed.Walk or Deed.Stride) || IsStroll(world, person, doing.Act))
            {
                continue;
            }
            var at = Cell.Of(world.Get<Position>(person));
            if (IsRoad(world, at))
            {
                // Stones do not wear. The old path beside a new road must heal, so it gets none of these steps.
                continue;
            }
            var cell = Trodden(world, old, at, doing.Act);
            var number = WornPatch.NumberOf(cell);
            if (!changed.TryGetValue(number, out var wear))
            {
                changed[number] = wear = old.TryGetValue(number, out var before) ? [.. before] : new int[WornPatch.Side * WornPatch.Side];
            }
            ref var worn = ref wear[WornPatch.PlaceOf(cell)];
            worn = Math.Min(WornGround.Most, worn + Step);
        }
        if (changed.Count > 0)
        {
            world.Set(CityHistory.Keeper(world), new WornGround(
            [
                .. patches.Where(patch => !changed.ContainsKey(patch.Number))
                    .Concat(changed.Where(item => item.Value.Any(worn => worn > 0)).Select(item => new WornPatch(item.Key, item.Value)))
                    .OrderBy(patch => patch.Number),
            ]));
        }
    }

    // The feet go to the worn ground beside them. The search for a way knows many equal ways over an open meadow, so
    // without this the people wear a wide field a little, and nobody sees a path. Only the two sides of the way count:
    // the worn ground ahead would take the steps of the ground before it, and the path would become a row of dots.
    private Cell Trodden(World world, Dictionary<int, int[]> old, Cell at, Act act)
    {
        var target = new Entity(act.Target);
        if (act.Target != 0 && !world.Has<Position>(target) && !world.Has<Building>(target))
        {
            return at;
        }
        var goal = act.Target == 0 ? Cell.Of(act.Place!) : Reach.Goal(world, target);
        var (east, south) = Heading(goal.C - at.C, goal.R - at.R);
        var (best, most) = (at, WearOf(old, at));
        foreach (var side in (ReadOnlySpan<Cell>)[new(Math.Max(0, at.C - south), Math.Max(0, at.R + east)), new(Math.Max(0, at.C + south), Math.Max(0, at.R - east))])
        {
            // The ground under a new house or a new road is still worn, but nobody wears it any more.
            if (WearOf(old, side) is var wear && wear > most && ways.Cost(world, side) > 0 && !IsRoad(world, side))
            {
                (best, most) = (side, wear);
            }
        }
        return best;
    }

    // Only a road is easier than flat grass.
    private bool IsRoad(World world, Cell cell) => ways.Cost(world, cell) is > 0 and < CostMap.Flat;

    // The nearest of the eight directions.
    private static (int East, int South) Heading(int east, int south) => (
        Math.Abs(east) * 2 > Math.Abs(south) ? Math.Sign(east) : 0,
        Math.Abs(south) * 2 > Math.Abs(east) ? Math.Sign(south) : 0);

    private static int WearOf(Dictionary<int, int[]> old, Cell cell) =>
        old.TryGetValue(WornPatch.NumberOf(cell), out var wear) ? wear[WornPatch.PlaceOf(cell)] : 0;

    // A stroll goes to any place near the home, and each time to another one. With them, the whole village becomes bare
    // and no path is clear. Each other walk to a place belongs to one of these.
    private static bool IsStroll(World world, Entity person, Act act) => act is { Deed: Deed.Walk, Target: 0 }
        && !world.Has<Errand>(person) && !world.Has<Journey>(person) && !world.Has<Controlled>(person)
        && !world.Has<Duty>(person) && !world.Has<Stay>(person) && !world.Has<Leaving>(person) && !world.Has<Flight>(person);

    private static int[] Healed(WornPatch patch) => [.. patch.Wear.Select(worn => worn - ((worn + Part - 1) / Part))];
}
