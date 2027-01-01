using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// The wood that the people of a camp can reach. It is an estimate and changes nothing in the world. A tree that several
/// camps share counts in parts.
/// </summary>
/// <param name="Logs">The logs of the trees that stand now.</param>
/// <param name="Close">The part of them with a short walk.</param>
/// <param name="Soon">The logs of the young trees that are ready in four days.</param>
/// <param name="InFourDays">What one camp of the city cuts in four days.</param>
public readonly record struct WoodSupply(int Logs, int Close, int Soon, int InFourDays)
{
    /// <summary>A cut tree is back after about four times four days, so such a wood gives as much as it loses.</summary>
    public const int ComesBack = 4;

    /// <summary>A good wood has so many times four days of it near the camp.</summary>
    public const int CloseTimes = 3;

    /// <summary>For how many times four days it lasts, in tenths.</summary>
    public int Tenths => (int)Math.Min(1_000, (Logs + Soon) * 10L / InFourDays);

    /// <summary>The wood comes back as fast as people cut it.</summary>
    public bool IsLasting => Logs + Soon >= InFourDays * ComesBack;

    /// <summary>The same, and most of it with short walks.</summary>
    public bool IsGood => IsLasting && Close >= InFourDays * CloseTimes;

    public bool IsEmpty => Logs + Soon == 0;
}

/// <summary>Counts the wood around a camp or around the plan of one.</summary>
public sealed class WoodNear(Ways ways)
{
    /// <summary>
    /// What a busy camp cuts in four days. The mean camp of 16 played cities in 20 days cuts 57, because it stops when the stores are
    /// full. The larger number warns a little early. A city with four days of its own history has a better one.
    /// </summary>
    internal const int UsualCut = 85;

    /// <summary>The part of it that one person cuts. A camp has three.</summary>
    public const int OfACutter = UsualCut / 3;

    /// <summary>A short walk, in the cost of the way: 60 metres.</summary>
    public const int Close = 300;

    /// <summary>The side of the square that a camp can reach, in cells.</summary>
    public const int Side = (2 * Woods.Farthest / CostMap.Flat) + 1;

    private readonly TreeMap _trees = new();
    private readonly KnownBorders _borders = new();

    /// <param name="world">The world.</param>
    /// <param name="camp">The camp, or the plan of one.</param>
    /// <param name="city">The city of its people.</param>
    /// <param name="self">The entity of a camp that stands already.</param>
    public WoodSupply Of(World world, Building camp, int city, Entity self = default)
    {
        var door = camp.Entrance;
        var isFree = Woods.FreeFor(world, city, Cell.Of(camp.Middle), _borders);
        var wayTo = ways.CostsFrom(world, door, Woods.Farthest);
        Cell[] others = [.. Ownership.All<Building>(world, city).Where(item => item.Component.Role == Role.Wood && item.Entity != self)
            .Select(item => item.Component.Entrance).Where(other => Apart(other, door) <= 2 * Woods.Farthest)];
        int? WayTo(Cell cell) => Woods.MayReach(cell, door) && isFree(cell) ? wayTo(cell) : null;
        int Part(Cell cell, int logs) => logs * 100 / (1 + others.Count(other => Woods.MayReach(cell, other)));

        var (now, close, soon) = (0, 0, 0);
        // With fog, the plan must not count trees that nobody saw.
        var knowsAll = Vision.Of(world).IsMapKnown;
        foreach (var (tree, cell) in _trees.Read(world))
        {
            if (Woods.MayReach(cell, door) && (knowsAll || !Sights.IsUnknown(world, city, cell)) && WayTo(cell) is { } way)
            {
                var logs = Part(cell, Timber.Logs(world.Get<Tree>(tree)));
                (now, close) = (now + logs, close + (way <= Close ? logs : 0));
            }
        }
        foreach (var (entity, young) in world.All<Sapling>())
        {
            var cell = Cell.Of(world.Get<Position>(entity));
            if (Woods.MayReach(cell, door) && young.Grown(world.Now + Calendar.FourDays) == 1000 && Reach.Goal(world, entity) is var beside && WayTo(beside) is not null)
            {
                soon += Part(beside, Timber.Logs(new(young.Kind, young.SizePermille, young.Turn)));
            }
        }
        return new(now / 100, close / 100, soon / 100, InFourDays(world, city));
    }

    /// <summary>
    /// How near each cell around the plan of a camp is for its woodcutters, for a picture: a square of
    /// <see cref="Side"/> cells with the door in its middle. It is 255 at the door and 0 where nobody of the camp cuts a tree.
    /// </summary>
    public byte[] Nearness(World world, Building camp, int city)
    {
        var door = camp.Entrance;
        var isFree = Woods.FreeFor(world, city, Cell.Of(camp.Middle), _borders);
        var wayTo = ways.CostsFrom(world, door, Woods.Farthest);
        var near = new byte[Side * Side];
        for (var i = 0; i < near.Length; i++)
        {
            var cell = new Cell(door.C + (i % Side) - (Side / 2), door.R + (i / Side) - (Side / 2));
            near[i] = isFree(cell) && wayTo(cell) is { } way ? (byte)(255 - (way * 190 / Woods.Farthest)) : (byte)0;
        }
        return near;
    }

    /// <summary>
    /// The logs of all trees that the city knows and can walk to, for a picture of the good places. A tree near its camps
    /// counts in parts.
    /// </summary>
    public IEnumerable<(Cell Cell, int Logs)> All(World world, int city)
    {
        var buildings = Ownership.All<Building>(world, city);
        var home = buildings.Count > 0 ? buildings[0].Component.Entrance : Cell.Of(Placement.TheLand(world).Start);
        var isFree = Woods.FreeFor(world, city, home, _borders);
        Cell[] camps = [.. buildings.Where(item => item.Component.Role == Role.Wood).Select(item => item.Component.Entrance)];
        var knowsAll = Vision.Of(world).IsMapKnown;
        foreach (var (tree, cell) in _trees.Read(world))
        {
            if ((knowsAll || !Sights.IsUnknown(world, city, cell)) && isFree(cell) && ways.CanReach(world, cell, home))
            {
                yield return (cell, Timber.Logs(world.Get<Tree>(tree)) / (1 + camps.Count(camp => Woods.MayReach(cell, camp))));
            }
        }
    }

    // The last four days of the city itself are better than the usual ones. A city with much wood stops its camps for a while, and a new camp
    // did not work all the time. So the number never gets very small.
    public static int InFourDays(World world, int city)
    {
        var before = city == Ownership.FirstCity && CityHistory.Of(world)?.Samples.Items is { Count: > 0 } samples
            ? samples.LastOrDefault(sample => sample.At <= world.Now - Calendar.FourDays) : null;
        var camps = Ownership.All<Building>(world, city).Count(item => item.Component.Role == Role.Wood && Buildings.Storage.IsReady(world, item.Entity));
        return before is null || camps == 0 ? UsualCut
            : Math.Clamp((GoodsLog.Of(world).Made[Good.Wood] - before.Goods.Made[Good.Wood]) / camps, UsualCut * 2 / 3, UsualCut * 3);
    }

    private static int Apart(Cell a, Cell b) => 10 * Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
