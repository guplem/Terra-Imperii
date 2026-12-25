using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Wilds;

/// <summary>
/// Puts the sources on the land of a new game: berries at the edge of a wood, straw in the open and at the water, and stones
/// here and there. It comes after the first villages, so it takes no ground from them. The places come from the noise of the
/// land and never from the random numbers of the world.
/// </summary>
internal static class WildStage
{
    private const int Slot = 28_000;
    private const int Bucket = 8_000;

    // Layers of the noise that no other stage uses.
    private const int Layer = 80;

    /// <summary>What each first village finds around it, with the groups of each kind.</summary>
    private static readonly (WildType Type, int Groups)[] First =
        [(WildType.Greens, 2), (WildType.LooseStones, 2), (WildType.HighGrass, 2), (WildType.BerryBush, 2), (WildType.FruitTree, 1)];

    private const int NearVillage = 34_000;
    private const int FarFromVillage = 78_000;
    private const int Tries = 90;

    public static void Grow(World world, ulong seed) => new Grower(world, seed).Run();

    private sealed class Grower(World world, ulong seed)
    {
        private readonly Land _land = Placement.TheLand(world);
        private readonly FixedNoise _noise = new(seed);
        private readonly Terrain.Generation.Reach _reach = new(Placement.TheLand(world));
        private readonly Dictionary<Cell, bool> _taken = [];
        private readonly Dictionary<(int, int), int> _trees = [];
        private readonly List<(Position At, WildType Type)> _groups = [];

        public void Run()
        {
            ReadTheLand();
            for (var row = 0; row < _land.Rows * Land.CellSize / Slot; row++)
            {
                for (var column = 0; column < _land.Columns * Land.CellSize / Slot; column++)
                {
                    var at = new Position(
                        (column * Slot) + _noise.Below(Slot, Layer, column, row),
                        (row * Slot) + _noise.Below(Slot, Layer + 1, column, row));
                    if (Choose(at, _noise.Below(1000, Layer + 2, column, row)) is { } type)
                    {
                        Plant(type, at);
                    }
                }
            }
            foreach (var city in Ownership.Cities(world))
            {
                Around(Ownership.Middle(world, city));
            }
        }

        private void ReadTheLand()
        {
            foreach (var (tree, _) in world.All<Tree>())
            {
                var at = world.Get<Position>(tree);
                var bucket = (at.X / Bucket, at.Z / Bucket);
                _trees[bucket] = _trees.GetValueOrDefault(bucket) + 1;
                Take(Cell.Of(at), 1);
            }
            foreach (var (stone, _) in world.All<StoneOutcrop>())
            {
                Take(Cell.Of(world.Get<Position>(stone)), 2);
            }
            foreach (var (entity, building) in world.All<Building>())
            {
                foreach (var cell in building.Cells().Append(building.Entrance))
                {
                    Take(cell, 2);
                }
                if (world.TryGet<Field>(entity, out var field))
                {
                    foreach (var cell in field.Cells)
                    {
                        Take(cell, 1);
                    }
                }
            }
        }

        private void Take(Cell cell, int around)
        {
            for (var r = -around; r <= around; r++)
            {
                for (var c = -around; c <= around; c++)
                {
                    _taken[new(cell.C + c, cell.R + r)] = true;
                }
            }
        }

        // What the ground and the trees around a place like. Most places stay empty.
        private WildType? Choose(Position at, int chance)
        {
            if (IsBank(at))
            {
                return chance < 420 ? WildType.Reeds : null;
            }
            var trees = Trees(at);
            return trees is >= 3 and <= 22
                ? chance < 260 ? WildType.BerryBush : chance < 330 ? WildType.Greens : null
                : trees > 22 ? null
                : chance < 80 ? WildType.HighGrass
                : chance < 130 ? WildType.Greens
                : chance < 215 ? WildType.LooseStones
                : chance < 250 ? WildType.FruitTree : null;
        }

        private bool IsBank(Position at) => _land.FreshWaterDistance(at.X, at.Z) is > 0 and < 9_000;

        // The trees up to about 12 m away.
        private int Trees(Position at)
        {
            var sum = 0;
            for (var i = 0; i < 9; i++)
            {
                sum += _trees.GetValueOrDefault(((at.X / Bucket) + (i % 3) - 1, (at.Z / Bucket) + (i / 3) - 1));
            }
            return sum;
        }

        // Each village has something of each kind near it, whatever the noise did.
        private void Around(Position village)
        {
            foreach (var (type, groups) in First)
            {
                var has = _groups.Count(group => group.Type == type && Actions.Reach.Near(group.At, village, FarFromVillage));
                for (var i = 0; i < Tries && has < groups; i++)
                {
                    var (layer, x, z) = (Layer + 10 + (int)type, village.X + i, village.Z);
                    var apart = NearVillage + (_noise.Below((FarFromVillage - NearVillage) / Tries, layer, x, z) + ((FarFromVillage - NearVillage) / Tries * i));
                    var (east, south) = (_noise.Below(2_001, layer + 20, x, z) - 1_000, _noise.Below(2_001, layer + 40, x, z) - 1_000);
                    var length = Math.Max(1, WholeMath.Root(((long)east * east) + ((long)south * south)));
                    var at = new Position(village.X + (int)(apart * east / length), village.Z + (int)(apart * south / length));

                    // The first tries want the ground that this kind likes, and the last ones take any.
                    var isLiked = type != WildType.BerryBush || Trees(at) >= 2 || i > Tries / 2;
                    if (IsInside(at) && isLiked && !_groups.Any(group => Actions.Reach.Near(group.At, at, 14_000)) && Plant(type, at))
                    {
                        has++;
                    }
                }
            }
        }

        private bool IsInside(Position at) => at.X > 0 && at.Z > 0 && at.X < _land.Columns * Land.CellSize && at.Z < _land.Rows * Land.CellSize;

        // A large one in the middle, and smaller ones around it. It is true when at least two stand, or the only tree.
        private bool Plant(WildType type, Position middle)
        {
            var wanted = type == WildType.FruitTree ? 1 : 3 + _noise.Below(2, Layer + 3, middle.X, middle.Z);
            List<(Position At, int Number)> places = [];
            for (var i = 0; i < 10 && places.Count < wanted; i++)
            {
                var spread = i == 0 ? 0 : 2_600 + (i * 260);
                var at = new Position(
                    middle.X + (spread == 0 ? 0 : _noise.Below((2 * spread) + 1, Layer + 4, middle.X + i, middle.Z) - spread),
                    middle.Z + (spread == 0 ? 0 : _noise.Below((2 * spread) + 1, Layer + 5, middle.X + i, middle.Z) - spread));
                if (Fits(type, at) && places.All(other => !Actions.Reach.Near(other.At, at, 2_300)))
                {
                    places.Add((at, i));
                }
            }
            if (places.Count < Math.Min(wanted, 2))
            {
                return false;
            }
            foreach (var (at, number) in places)
            {
                var size = (number == 0 ? 1_000 : 780) + _noise.Below(280, Layer + 6, at.X, at.Z);
                var entity = world.Create();
                world.Set(entity, at);
                world.Set(entity, new Wild(type, size, _noise.Below(360, Layer + 7, at.X, at.Z), type.Most()));
                Take(Cell.Of(at), type == WildType.FruitTree ? 2 : 0);
            }
            _groups.Add((middle, type));
            return true;
        }

        private bool Fits(WildType type, Position at)
        {
            var cell = Cell.Of(at);
            if (!IsInside(at) || _taken.ContainsKey(cell) || cell.C >= _land.Columns || cell.R >= _land.Rows || !_reach.At(cell.C, cell.R))
            {
                return false;
            }
            var ground = _land.GroundAt(at.X, at.Z);
            var isDry = _land.SurfaceAt(cell) is var water && (water == Land.NoWater || water < _land.HeightAt(at.X, at.Z) - 300);
            return type switch
            {
                WildType.Reeds => ground is Ground.Grass or Ground.River or Ground.Sand && _land.FreshWaterDistance(at.X, at.Z) < 9_000,
                WildType.LooseStones => isDry && ground is Ground.Grass or Ground.Sand,
                _ => isDry && ground == Ground.Grass,
            };
        }
    }

    private static int Most(this WildType type) => WildKinds.Of(type).Most;
}
