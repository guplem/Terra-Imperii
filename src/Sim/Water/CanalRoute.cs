using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Water;

/// <summary>Finds a way for a canal: from the water, never up, along the hill and around houses and fields.</summary>
public static class CanalRoute
{
    // The cost of a cell. A short canal is better than one with no tree in its way.
    private const int Step = 20;
    private const int Tree = 10;
    private const int Road = 40;

    // For each cell away from the straight line, so that the canal goes where the player drew it.
    private const int OffLine = 3;

    /// <summary>A click in the middle of the river means its bank.</summary>
    private const int NearBank = 12;

    /// <summary>How far a canal can go around something, in cells.</summary>
    private const int Detour = 16;

    /// <summary>How far away the river can be from a field, in cells.</summary>
    private const int FarRiver = 80;

    /// <summary>
    /// The canal between two places, or null when there is no way. One of them must be at the river or at a canal, and it
    /// does not matter which one.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="from">One end.</param>
    /// <param name="to">The other end.</param>
    /// <param name="planned">Canals that the world gets before this one, because their orders still wait.</param>
    /// <param name="city">The city that digs. It must know the land.</param>
    public static CellList? Between(World world, Cell from, Cell to, IEnumerable<Cell>? planned = null, int city = Ownership.FirstCity)
    {
        var ground = new Ground(world, city, planned ?? [], null);
        var start = ground.Source(from) ?? ground.Source(to);
        if (start is not { } source)
        {
            return null;
        }
        var goal = ground.Source(from) is null ? from : to;
        // From bank to bank, or a click on the river.
        goal = ground.Source(goal)?.Cell ?? goal;
        var box = Box.Around(source.Cell, goal, Detour);
        // A canal to a field ends beside it.
        var goals = new CellMarks(ground.FieldAt(goal) is { } field ? field.SelectMany(Canals.Around) : [goal]);
        var end = Box.Around(new(goals.Min(cell => cell.C), goals.Min(cell => cell.R)), new(goals.Max(cell => cell.C), goals.Max(cell => cell.R)), 0);
        return ground.Search([source], goals, box, cell => Apart(source.Cell, goal, cell) * OffLine, ground.LeastCost(end));
    }

    /// <summary>A canal to each field of the city that is too dry, when a way exists.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city of the fields.</param>
    /// <param name="mayUse">The land where the city can dig, or null for all.</param>
    /// <param name="asKnown">Only with what the city knows. Something hidden can still be in the way.</param>
    internal static IEnumerable<CellList> ToDryFields(World world, int city, Func<Cell, bool>? mayUse = null, bool asKnown = false)
    {
        var climate = Climate.Of(world);
        if (climate.UsualSupply(0) >= Climate.Poor)
        {
            yield break;
        }
        Ground? ground = null;
        foreach (var (_, field) in Ownership.All<Field>(world, city))
        {
            if (climate.UsualSupply(field.Water(world)) < Climate.Poor && (ground ??= new(world, city, [], mayUse, asKnown)).ToField(field) is { } way)
            {
                yield return way;
            }
        }
    }

    // The distance to the straight line, in cells.
    private static int Apart(Cell a, Cell b, Cell at)
    {
        long dc = b.C - a.C;
        long dr = b.R - a.R;
        var length = WholeMath.Root((dc * dc) + (dr * dr));
        return length == 0 ? 0 : (int)(Math.Abs((dc * (at.R - a.R)) - (dr * (at.C - a.C))) / length);
    }

    private readonly record struct Box(int West, int North, int East, int South)
    {
        public static Box Around(Cell a, Cell b, int margin) =>
            new(Math.Min(a.C, b.C) - margin, Math.Min(a.R, b.R) - margin, Math.Max(a.C, b.C) + margin, Math.Max(a.R, b.R) + margin);

        /// <summary>The steps from a cell to this box.</summary>
        public int Apart(Cell cell) =>
            Math.Max(0, Math.Max(West - cell.C, cell.C - East)) + Math.Max(0, Math.Max(North - cell.R, cell.R - South));

        public int Count => (East - West + 1) * (South - North + 1);

        public int IndexOf(Cell cell) => ((cell.R - North) * (East - West + 1)) + cell.C - West;

        public Cell CellAt(int index) => new(West + (index % (East - West + 1)), North + (index / (East - West + 1)));

        public bool Has(Cell cell) => cell.C >= West && cell.R >= North && cell.C <= East && cell.R <= South;
    }

    // What is on the ground now.
    private sealed class Ground
    {
        private const int DeadEnd = int.MaxValue;

        private readonly Land _land;
        private readonly CellMarks _taken = new([]);
        private readonly CellMarks _roads = new([]);
        private readonly CellMarks _canals;
        private readonly List<CellMarks> _fields = [];
        private readonly Dictionary<Cell, int> _levels;
        private readonly Func<Cell, bool> _mayUse;

        // Most fields that need this have no way at all, and a land has many trees.
        private readonly Lazy<CellMarks> _trees;

        public Ground(World world, int city, IEnumerable<Cell> planned, Func<Cell, bool>? mayUse, bool asKnown = false)
        {
            var isMapKnown = Vision.Of(world).IsMapKnown;
            _mayUse = cell => (isMapKnown || !Sights.IsUnknown(world, city, cell)) && mayUse?.Invoke(cell) != false;
            _land = Placement.TheLand(world);
            _canals = Canals.Staying(world, asKnown ? city : null);
            _canals.Add(planned);
            _levels = Canals.Levels(_land, _canals);
            foreach (var (entity, building) in world.All<Building>())
            {
                if (asKnown && Sights.IsHidden(world, city, entity.Id))
                {
                    continue;
                }
                if (building.Kind.Open)
                {
                    if (building.Kind.Deck != null)
                    {
                        _taken.Add(building.Cells());
                        _taken.Add(Crossings.Mouths(building));
                    }
                    else if (building.Role == Role.Road)
                    {
                        _roads.Add(building.Entrance);
                    }
                    else if (!_canals.Has(building.Entrance))
                    {
                        _taken.Add(building.Entrance);
                    }
                    continue;
                }
                _taken.Add(building.Cells());
                _taken.Add(building.Entrance);
                if (world.TryGet<Field>(entity, out var field))
                {
                    _taken.Add(field.Cells);
                    _fields.Add(new(field.Cells));
                }
            }
            _taken.Add(world.All<Pile>().Where(item => !Placement.IsUnseenPile(world, item.Entity, asKnown ? city : null)).Select(item => Cell.Of(world.Get<Position>(item.Entity))));
            _taken.Add(Placement.KnownGraves(world, asKnown ? city : null));
            _trees = new(() => new(world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity)))));
        }

        /// <summary>The nearest cell to this one where a canal can take water, and the height of that water.</summary>
        public (Cell Cell, int Level)? Source(Cell near)
        {
            for (var ring = 0; ring <= (IsRiver(near) ? NearBank : 1); ring++)
            {
                // The sides of the ring come before its corners, so a click opposite a canal finds that canal.
                for (var off = 0; off <= ring; off++)
                {
                    Cell[] places =
                    [
                        new(near.C + ring, near.R - off), new(near.C + ring, near.R + off), new(near.C - ring, near.R - off), new(near.C - ring, near.R + off),
                        new(near.C - off, near.R - ring), new(near.C + off, near.R - ring), new(near.C - off, near.R + ring), new(near.C + off, near.R + ring),
                    ];
                    foreach (var cell in places)
                    {
                        if (LevelAt(cell) is { } level)
                        {
                            return (cell, level);
                        }
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// The least cost from a cell to a place, so that the search goes there first. The steps in an old canal cost nearly
        /// nothing, so no way is surely dearer than the one from the canal that is nearest to the place.
        /// </summary>
        public Func<Cell, int> LeastCost(Box end)
        {
            var most = _canals.Select(end.Apart).DefaultIfEmpty(int.MaxValue / Step).Min();
            return cell => Math.Min(end.Apart(cell), most) * Step;
        }

        public CellMarks? FieldAt(Cell cell) => _fields.FirstOrDefault(field => field.Has(cell));

        public CellList? ToField(Field field)
        {
            var land = new CellMarks(field.Cells);
            var (first, last) = (new Cell(land.Min(cell => cell.C), land.Min(cell => cell.R)), new Cell(land.Max(cell => cell.C), land.Max(cell => cell.R)));
            var box = Box.Around(first, last, FarRiver);
            return Search(null, new(field.Cells.SelectMany(Canals.Around)), box, _ => 0, _ => 0);
        }

        /// <summary>
        /// How high the water must be in each cell of the box, so that it still comes to a goal, or <see cref="DeadEnd"/>.
        /// It begins at the goals, so it soon ends below a hill, and each cell has one visit.
        /// </summary>
        private int[] Needs(CellMarks goals, Box box)
        {
            const int unseen = int.MinValue;
            var needs = new int[box.Count];
            Array.Fill(needs, unseen);
            var open = new PriorityQueue<Cell, int>();
            void See(Cell cell, int after)
            {
                if (!box.Has(cell) || needs[box.IndexOf(cell)] != unseen)
                {
                    return;
                }
                // The lowest need comes first, so the first visit of a cell is the best one. A cell that is too low for the
                // first visit is also too low for the others.
                var need = IsFree(cell) ? Math.Max(after, Canals.LeastLevel(_land, cell)) : DeadEnd;
                if (need != DeadEnd && Canals.HighestLevel(_land, cell) < need)
                {
                    need = DeadEnd;
                }
                needs[box.IndexOf(cell)] = need;
                if (need != DeadEnd)
                {
                    open.Enqueue(cell, need);
                }
            }
            foreach (var goal in goals)
            {
                See(goal, unseen);
            }
            while (open.TryDequeue(out var cell, out var need))
            {
                foreach (var next in Canals.Around(cell))
                {
                    See(next, need);
                }
            }
            for (var i = 0; i < needs.Length; i++)
            {
                needs[i] = needs[i] == unseen ? DeadEnd : needs[i];
            }
            return needs;
        }

        /// <summary>
        /// The cheapest way from a source to a goal. It is null when there is none, or when the whole way is already a canal.
        /// The cheapest way to a cell can go through a dip, and then the water is too low for the hill behind it. So a cell
        /// keeps each way that is cheaper or higher than its other ones.
        /// </summary>
        /// <param name="sources">Where the water comes from, and its height. Null means all water in the box.</param>
        /// <param name="goals">The canal can end in each of these cells.</param>
        /// <param name="box">The search never leaves it.</param>
        /// <param name="extra">An extra cost of a cell.</param>
        /// <param name="left">The least cost from a cell to the goal, so that the search goes there first.</param>
        public CellList? Search(IReadOnlyList<(Cell Cell, int Level)>? sources, CellMarks goals, Box box, Func<Cell, int> extra, Func<Cell, int> left)
        {
            var needs = Needs(goals, box);
            List<(Cell Cell, int Cost, int Level, int Before)> ways = [];
            var best = new Dictionary<Cell, List<int>>();
            var open = new PriorityQueue<int, (int Cost, int Order)>();
            void See(Cell cell, int cost, int from, int before)
            {
                if (!box.Has(cell) || needs[box.IndexOf(cell)] is var need && need == DeadEnd || Canals.LevelIn(_land, cell, from) is not { } level || level < need)
                {
                    return;
                }
                cost += _canals.Has(cell) ? 1 : Step + (_trees.Value.Has(cell) ? Tree : 0) + (_roads.Has(cell) ? Road : 0) + extra(cell);
                if (!best.TryGetValue(cell, out var others))
                {
                    best[cell] = others = [];
                }
                foreach (var other in others)
                {
                    if (ways[other].Cost <= cost && ways[other].Level >= level)
                    {
                        return;
                    }
                }
                others.RemoveAll(other => ways[other].Cost >= cost && ways[other].Level <= level);
                others.Add(ways.Count);
                // Of two equal ways, the first one wins on each computer.
                open.Enqueue(ways.Count, (cost + left(cell), ways.Count));
                ways.Add((cell, cost, level, before));
            }
            foreach (var (cell, level) in sources ?? AllWater(needs, box))
            {
                See(cell, 0, level, -1);
            }
            while (open.TryDequeue(out var at, out _))
            {
                var (cell, cost, level, _) = ways[at];
                if (!best[cell].Contains(at))
                {
                    continue;
                }
                if (goals.Has(cell))
                {
                    return New(at);
                }
                foreach (var next in Canals.Around(cell))
                {
                    See(next, cost, level, at);
                }
            }
            return null;

            CellList? New(int end)
            {
                // An old canal can bring the water, but only when its water is high enough. A dry canal needs the new part.
                List<Cell> cells = [];
                for (var at = end; at >= 0; at = ways[at].Before)
                {
                    var (cell, _, level, _) = ways[at];
                    if (_levels.TryGetValue(cell, out var old) && old >= level)
                    {
                        break;
                    }
                    if (!_canals.Has(cell))
                    {
                        cells.Add(cell);
                    }
                }
                cells.Reverse();
                return cells.Count is 0 or > PlaceCanal.MostCells ? null : new(cells);
            }
        }

        // From west to east in each row, so that each computer sees the same first way of two equal ones.
        private List<(Cell Cell, int Level)> AllWater(int[] needs, Box box)
        {
            List<(Cell, int)> found = [];
            for (var i = 0; i < needs.Length; i++)
            {
                if (needs[i] != DeadEnd && box.CellAt(i) is var cell && LevelAt(cell) is { } level)
                {
                    found.Add((cell, level));
                }
            }
            return found;
        }

        private bool IsRiver(Cell cell) => _land.GroundAt(cell.Center.X, cell.Center.Z) == Terrain.Ground.River;

        private int? LevelAt(Cell cell) => !IsFree(cell) ? null
            : _levels.TryGetValue(cell, out var level) ? level
            : Canals.RiverBeside(_land, cell);

        private bool IsFree(Cell cell) => _canals.Has(cell)
            || (!_taken.Has(cell) && Placement.Ground(_land, cell) == Refusal.None && Rise(cell) <= BuildingKinds.Shared(BuildingKinds.Simplest(Role.Canal)).MostRise && _mayUse(cell));

        private int Rise(Cell cell)
        {
            var (low, high) = _land.HeightRange(cell.C * Land.CellSize, cell.R * Land.CellSize, Land.CellSize, Land.CellSize);
            return high - low;
        }
    }
}
