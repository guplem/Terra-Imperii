using Terra.Play.Words;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Build;

/// <summary>What a building in the hand looks for. The ground shows it in colors.</summary>
public enum LandWish
{
    None,

    /// <summary>A well stands only over ground water.</summary>
    Water,

    /// <summary>A wood camp fits everywhere, but it lives from the trees around it.</summary>
    Wood,

    /// <summary>A hunters' camp lives from the animals that its people can reach.</summary>
    Game,

    /// <summary>A gatherers' camp lives from what grows and lies around it.</summary>
    Gather,

    /// <summary>A farm needs soil, and its plants need water.</summary>
    Soil,

    /// <summary>A sheepfold needs free grass and water near.</summary>
    Grazing,
}

/// <summary>
/// How good each place of the land is for a building, as a picture for the shader of the ground. From <see cref="Fair"/> on,
/// a place is possible, and from <see cref="Good"/> on it is good.
/// </summary>
/// <param name="Width">The points from west to east.</param>
/// <param name="Height">The points from north to south.</param>
/// <param name="Step">The metres between two points.</param>
/// <param name="First">The place of the first point, in metres from the corner of the land.</param>
/// <param name="Shades">One byte for each point, row after row.</param>
public sealed partial record GiftPicture(int Width, int Height, float Step, float First, byte[] Shades)
{
    public const int Fair = 85;
    public const int Good = 170;

    // The trees stand in squares of so many cells. A smaller square shows no better place.
    private const int Block = 4;
    private const int Farthest = 100;
    private const int Close = 60;

    /// <summary>What the ground must show for this building, or nothing when each place is equal.</summary>
    public static LandWish Of(World world, BuildingType type) => BuildingKinds.RoleOf(type) switch
    {
        Role.Water when GroundWater.Of(world) is not null => LandWish.Water,
        Role.Wood => LandWish.Wood,
        Role.Hunt => LandWish.Game,
        Role.Gather => LandWish.Gather,
        Role.Farm => LandWish.Soil,
        Role.Herd => LandWish.Grazing,
        _ => LandWish.None,
    };

    /// <summary>It takes longer than one picture, so another thread makes it from a copy of the world.</summary>
    /// <param name="world">The world.</param>
    /// <param name="wish">What the building looks for.</param>
    /// <param name="lacking">What the city lacks most of the things that people gather.</param>
    public static GiftPicture Make(World world, LandWish wish, Good lacking = Sim.Goods.Good.None) => wish switch
    {
        LandWish.Gather => Gather(world, lacking),
        LandWish.Soil => Soil(world),
        LandWish.Grazing => Grazing(world),
        LandWish.Wood => Wood(world),
        LandWish.Game => Game(world),
        _ => Water(world),
    };

    private static GiftPicture Water(World world)
    {
        var land = world.All<Land>()[0].Component;
        var water = GroundWater.Of(world);
        var (wide, high) = (land.Columns, land.Rows);
        var shades = new byte[wide * high];
        Parallel.For(0, high, r =>
        {
            for (var c = 0; c < wide; c++)
            {
                var at = new Cell(c, r).Center;
                var isDry = land.StepCost(c, r) > 0 && land.GroundAt(at.X, at.Z) is not (Ground.River or Ground.Sea);
                shades[(r * wide) + c] = isDry ? water?.ShadeAt(at) ?? byte.MaxValue : (byte)0;
            }
        });
        return new(wide, high, Land.CellSize / 1000f, Land.CellSize / 2000f, shades);
    }

    // A straight line on this side of the water is enough for a picture. The words at the pointer know the true way. Nearer to the
    // herds it is a little better.
    private static GiftPicture Game(World world)
    {
        var land = world.All<Land>()[0].Component;
        var (wide, high) = ((land.Columns + Block - 1) / Block, (land.Rows + Block - 1) / Block);
        const int size = Block * Land.CellSize / 1000;
        var (borders, ways) = (new Territory(), new Ways());
        var herds = HuntWords.Known(world).Where(herd => herd.Spare > 0 && HuntWords.IsFree(world, borders, herd)).ToArray();
        var shades = new byte[wide * high];
        for (var r = 0; r < high; r++)
        {
            for (var c = 0; c < wide; c++)
            {
                var middle = new Cell((c * Block) + (Block / 2), (r * Block) + (Block / 2));
                if (land.StepCost(middle.C, middle.R) == 0)
                {
                    continue;
                }
                foreach (var herd in herds)
                {
                    long dx = herd.Home.X - middle.Center.X;
                    long dz = herd.Home.Z - middle.Center.Z;
                    var near = ((long)HuntRules.Near * HuntRules.Near) - (dx * dx) - (dz * dz);
                    if (near >= 0 && ways.CanReach(world, middle, Cell.Of(herd.Home)))
                    {
                        var least = HuntWords.IsLarge(herd) ? Good : Fair;
                        shades[(r * wide) + c] = (byte)Math.Max(shades[(r * wide) + c], least + (near * (Good - Fair - 1) / ((long)HuntRules.Near * HuntRules.Near)));
                    }
                }
            }
        }
        return new(wide, high, size, size / 2f, shades);
    }

    // The straight way is enough for a picture. The words at the pointer know the true one.
    private static GiftPicture Wood(World world)
    {
        var land = world.All<Land>()[0].Component;
        var (wide, high) = ((land.Columns + Block - 1) / Block, (land.Rows + Block - 1) / Block);
        const int size = Block * Land.CellSize / 1000;
        var logs = new int[wide * high];
        foreach (var (cell, units) in new WoodNear(new Ways()).All(world, Ownership.FirstCity))
        {
            logs[(cell.R / Block * wide) + (cell.C / Block)] += units;
        }
        var cut = WoodNear.InFourDays(world, Ownership.FirstCity);
        var around = (from r in Enumerable.Range(-Farthest / size, (2 * Farthest / size) + 1)
                      from c in Enumerable.Range(-Farthest / size, (2 * Farthest / size) + 1)
                      let apart = ((r * r) + (c * c)) * size * size
                      where apart <= Farthest * Farthest
                      select (C: c, R: r, IsClose: apart <= Close * Close)).ToArray();
        var knowsAll = Vision.Of(world).IsMapKnown;
        var shades = new byte[wide * high];
        Parallel.For(0, high, r =>
        {
            for (var c = 0; c < wide; c++)
            {
                var middle = new Cell((c * Block) + (Block / 2), (r * Block) + (Block / 2));
                if (land.StepCost(middle.C, middle.R) == 0 || (!knowsAll && Sights.Of(world, Ownership.FirstCity, middle.Center) == View.Unknown))
                {
                    continue;
                }
                var (all, close) = (0L, 0L);
                foreach (var (dc, dr, isClose) in around)
                {
                    if (c + dc >= 0 && r + dr >= 0 && c + dc < wide && r + dr < high && logs[((r + dr) * wide) + c + dc] is > 0 and var units)
                    {
                        (all, close) = (all + units, close + (isClose ? units : 0));
                    }
                }
                // Enough trees for a wood that comes back make fair ground. When many of them are near, it is good.
                shades[(r * wide) + c] = (byte)Math.Max(
                    Math.Min(Good - 20, all * Fair / (cut * WoodSupply.ComesBack)),
                    Math.Min(byte.MaxValue, Math.Min(close * Good / (cut * WoodSupply.CloseTimes), all * Good / (cut * WoodSupply.ComesBack))) is var good && good >= Good ? good : 0);
            }
        });
        return new(wide, high, size, size / 2f, shades);
    }
}
