using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Build;

/// <summary>The pictures of the buildings that live from plants: gatherers, farms and sheepfolds.</summary>
public sealed partial record GiftPicture
{
    // In cells, a little less than the true way of 100 metres, because the picture goes in a straight line.
    private const int GatherReach = 40;

    // So many units are enough of one good for a camp: three full sources.
    private const int Plenty = 12;

    // Half of the usual speed of growth.
    private const int GoodSoil = 50;

    // In cells and millimetres, as the flock walks. See Pastures.
    private const int FirstMeadow = 9;
    private const int LastMeadow = 26;
    private const int FarWater = 90_000;

    private static GiftPicture Gather(World world, Good lacking)
    {
        var land = world.All<Land>()[0].Component;
        var (wide, high) = ((land.Columns + Block - 1) / Block, (land.Rows + Block - 1) / Block);
        const int size = Block * Land.CellSize / 1000;
        var (wanted, other) = (new int[wide * high], new int[wide * high]);
        foreach (var source in new WildNear(new Ways()).All(world, Ownership.FirstCity))
        {
            var units = lacking == Sim.Goods.Good.None || source.Good == lacking ? wanted : other;
            units[(source.Cell.R / Block * wide) + (source.Cell.C / Block)] += source.Now + source.Later;
        }
        const int reach = GatherReach / Block;
        var shades = new byte[wide * high];
        Parallel.For(0, high, r =>
        {
            for (var c = 0; c < wide; c++)
            {
                if (IsDark(world, land, c, r))
                {
                    continue;
                }
                var (most, rest) = (0, 0);
                for (var dr = -reach; dr <= reach; dr++)
                {
                    for (var dc = -reach; dc <= reach; dc++)
                    {
                        if ((dr * dr) + (dc * dc) <= reach * reach && c + dc >= 0 && r + dr >= 0 && c + dc < wide && r + dr < high)
                        {
                            (most, rest) = (most + wanted[((r + dr) * wide) + c + dc], rest + other[((r + dr) * wide) + c + dc]);
                        }
                    }
                }
                // With nothing lacking, only much of everything together is green.
                var enough = lacking == Sim.Goods.Good.None ? Plenty * 3 : Plenty;
                shades[(r * wide) + c] = (byte)(most >= enough ? Math.Min(byte.MaxValue, GiftPicture.Good + 10 + most - enough)
                    : most + rest > 0 ? Math.Min(Good - 20, Fair + ((most + rest) * 2)) : 0);
            }
        });
        return new(wide, high, size, size / 2f, shades);
    }

    // Where a field cannot be, the ground stays plain.
    private static GiftPicture Soil(World world)
    {
        var land = world.All<Land>()[0].Component;
        var (wide, high) = (land.Columns, land.Rows);
        var (climate, year) = (Climate.Of(world), world.Now / Calendar.TicksPerYear);
        var canals = WaterPlaces.Canals(world);
        var taken = Taken(world);
        var knowsAll = Vision.Of(world).IsMapKnown;
        var shades = new byte[wide * high];
        Parallel.For(0, high, r =>
        {
            for (var c = 0; c < wide; c++)
            {
                var cell = new Cell(c, r);
                var at = cell.Center;
                var fertility = land.FertilityAt(at.X, at.Z);
                if (fertility < Farms.LeastFertility || taken.Contains(cell) || Placement.Ground(land, cell) != Refusal.None
                    || (!knowsAll && Sights.Of(world, Ownership.FirstCity, at) == View.Unknown))
                {
                    continue;
                }
                var growth = fertility * climate.UsualSupply(WaterPlaces.At(land, canals, cell)) / Climate.Enough;
                shades[(r * wide) + c] = (byte)(growth >= GoodSoil ? GiftPicture.Good + 10 + (growth - GoodSoil) : Fair + 20 + growth);
            }
        });
        return new(wide, high, Land.CellSize / 1000f, Land.CellSize / 2000f, shades);
    }

    // Green where free grass and water are both near, yellow where one is far.
    private static GiftPicture Grazing(World world)
    {
        var land = world.All<Land>()[0].Component;
        var (wide, high) = ((land.Columns + Block - 1) / Block, (land.Rows + Block - 1) / Block);
        const int size = Block * Land.CellSize / 1000;
        var taken = Taken(world);
        foreach (var (tree, _) in world.All<Tree>())
        {
            taken.Add(Cell.Of(world.Get<Position>(tree)));
        }
        static Cell Middle(int c, int r) => new((c * Block) + (Block / 2), (r * Block) + (Block / 2));
        var meadow = new bool[wide * high];
        for (var i = 0; i < meadow.Length; i++)
        {
            var cell = Middle(i % wide, i / wide);
            meadow[i] = Pastures.IsGrass(land, cell) && !taken.Contains(cell);
        }
        Cell[] wells = [.. Ownership.All<Building>(world, Ownership.FirstCity).Where(item => item.Component.Role == Role.Water).Select(item => item.Component.Entrance)];
        const int first = FirstMeadow / Block;
        const int last = LastMeadow / Block;
        var shades = new byte[wide * high];
        Parallel.For(0, high, r =>
        {
            for (var c = 0; c < wide; c++)
            {
                if (IsDark(world, land, c, r))
                {
                    continue;
                }
                var hasGrass = false;
                for (var dr = -last; dr <= last && !hasGrass; dr++)
                {
                    for (var dc = -last; dc <= last && !hasGrass; dc++)
                    {
                        hasGrass = Math.Max(Math.Abs(dr), Math.Abs(dc)) >= first && c + dc >= 0 && r + dr >= 0 && c + dc < wide && r + dr < high && meadow[((r + dr) * wide) + c + dc];
                    }
                }
                var middle = Middle(c, r);
                var hasWater = land.FreshWaterDistance(middle.Center.X, middle.Center.Z) <= FarWater
                    || wells.Any(well => Math.Max(Math.Abs(well.C - middle.C), Math.Abs(well.R - middle.R)) <= FarWater / Land.CellSize);
                shades[(r * wide) + c] = (byte)(hasGrass && hasWater ? GiftPicture.Good + 30 : hasGrass || hasWater ? Fair + 35 : 0);
            }
        });
        return new(wide, high, size, size / 2f, shades);
    }

    // No way leads there, or the city never saw it.
    private static bool IsDark(World world, Land land, int c, int r)
    {
        var middle = new Cell((c * Block) + (Block / 2), (r * Block) + (Block / 2));
        return land.StepCost(middle.C, middle.R) == 0
            || (!Vision.Of(world).IsMapKnown && Sights.Of(world, Ownership.FirstCity, middle.Center) == View.Unknown);
    }

    // The cells of the buildings and the fields that the city knows.
    private static HashSet<Cell> Taken(World world)
    {
        HashSet<Cell> taken = [];
        foreach (var (entity, building) in world.All<Building>())
        {
            if (Sights.IsHidden(world, Ownership.FirstCity, entity.Id))
            {
                continue;
            }
            taken.UnionWith(building.Cells());
            if (world.TryGet<Field>(entity, out var field))
            {
                taken.UnionWith(field.Cells);
            }
        }
        return taken;
    }
}
