using Godot;
using Terra.Game.Land;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Farms;

/// <summary>
/// A piece of ground with a new surface, such as a field or a road. It lies on the land like a cloth. The cells melt
/// together, so that a stair of squares becomes one soft shape. The alpha of each point says how far it is inside.
/// </summary>
internal static class Patch
{
    private const float Cell = SimLand.CellSize / 1000f;

    // The value of the border. A single cell is then a round place that is a little wider than the cell.
    private const float Border = 0.5f;

    /// <summary>
    /// The ground below a building. At a slanted one it follows the walls, because its cells would make a stair around them.
    /// </summary>
    /// <param name="land">The land below.</param>
    /// <param name="building">The building.</param>
    /// <param name="spread">How far a cell reaches, in cells.</param>
    /// <param name="lift">The height over the ground, in metres.</param>
    /// <param name="withDoor">The ground before the door too.</param>
    /// <param name="more">The earth that rises from this ground to the floor of the building.</param>
    /// <param name="at">The place of that earth.</param>
    public static ArrayMesh Below(
        LandView land, Building building, float spread, float lift, bool withDoor = false, (List<Vector3> Places, List<Color> Colors, List<int> Faces)? more = null, Transform3D at = default)
    {
        Cell[] cells = [.. withDoor ? building.Cells().Append(building.Entrance) : building.Cells()];
        var (places, colors, faces) = building.Slant is null ? Points(land, cells, 3, spread, lift) : Points(land, cells, 4, spread, lift, value: Around(building, withDoor));
        if (more is { } earth)
        {
            var first = places.Count;
            places.AddRange(earth.Places.Select(place => at * place));
            colors.AddRange(earth.Colors);
            faces.AddRange(earth.Faces.Select(point => first + point));
        }
        return Of((places, colors, faces));
    }

    // The same soft border as around the cells, at this distance from the walls.
    private static Func<float, float, float> Around(Building building, bool withDoor)
    {
        const float edge = 0.3f;
        const float soft = 1.6f;
        const float step = 1.1f;
        var turn = Mathf.DegToRad(building.Degrees);
        var (ahead, aside) = (new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn)), new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)));
        var middle = new Vector2(building.Middle.X, building.Middle.Z) / 1000;
        var half = new Vector2(building.Kind.Width, building.Kind.Depth) * Cell / 2;
        return (x, z) =>
        {
            var way = new Vector2(x, z) - middle;
            var place = new Vector2(way.Dot(aside), way.Dot(ahead));
            var far = (place.Abs() - half).Max(Vector2.Zero).Length();
            far = withDoor ? Mathf.Min(far, Mathf.Max(0, place.DistanceTo(new(building.DoorAside / 1000f, half.Y + step)) - step + 0.2f)) : far;
            return Mathf.Clamp(Border + ((edge - far) / soft), 0, 1.2f);
        };
    }

    /// <param name="land">The land below.</param>
    /// <param name="cells">The cells to cover.</param>
    /// <param name="steps">The small squares on each side of a cell. More gives softer borders.</param>
    /// <param name="spread">How far a cell reaches, in cells. A low value gives a narrow road.</param>
    /// <param name="lift">The height over the ground, in metres.</param>
    /// <param name="bump">An extra height for a place, such as a furrow. It gets the value inside too.</param>
    /// <param name="whole">All cells of the shape, when this piece is only a part of it.</param>
    /// <param name="value">How far a place is inside, for a shape that does not come from the cells.</param>
    public static ArrayMesh Over(
        LandView land, IReadOnlyCollection<Cell> cells, int steps, float spread, float lift, Func<float, float, float, float>? bump = null,
        IReadOnlyCollection<Cell>? whole = null, Func<float, float, float>? value = null) =>
        Of(Points(land, cells, steps, spread, lift, bump, whole, value));

    private static (List<Vector3> Places, List<Color> Colors, List<int> Faces) Points(
        LandView land, IReadOnlyCollection<Cell> cells, int steps, float spread, float lift, Func<float, float, float, float>? bump = null,
        IReadOnlyCollection<Cell>? whole = null, Func<float, float, float>? value = null)
    {
        var inside = (whole ?? cells).ToHashSet();
        var around = cells.SelectMany(cell => Around(cell)).ToHashSet();
        var points = new Dictionary<(int, int), int>();
        List<Vector3> places = [];
        List<Color> colors = [];
        List<int> faces = [];
        int Point(int column, int row)
        {
            if (points.TryGetValue((column, row), out var known))
            {
                return known;
            }
            var (x, z) = (column * Cell / steps, row * Cell / steps);
            var deep = value?.Invoke(x, z) ?? Value(inside, spread, x, z);
            places.Add(new(x, land.HeightAt(x, z) + Over(deep, lift, bump, x, z), z));
            colors.Add(new Color(1, 1, 1, Mathf.Clamp(deep / (2 * Border), 0, 1)));
            return points[(column, row)] = places.Count - 1;
        }
        foreach (var cell in around)
        {
            for (var row = cell.R * steps; row < (cell.R + 1) * steps; row++)
            {
                for (var column = cell.C * steps; column < (cell.C + 1) * steps; column++)
                {
                    var (a, b) = (Point(column, row), Point(column + 1, row));
                    var (c, d) = (Point(column, row + 1), Point(column + 1, row + 1));
                    if (Mathf.Max(Mathf.Max(colors[a].A, colors[b].A), Mathf.Max(colors[c].A, colors[d].A)) > 0.3f)
                    {
                        // The same diagonal as the ground, else the ground comes through.
                        faces.AddRange([a, b, c, b, d, c]);
                    }
                }
            }
        }
        return (places, colors, faces);
    }

    /// <summary>The height of the same surface at a place, with its flat faces. So a thing can lie on it.</summary>
    public static Func<float, float, float> Surface(LandView land, IReadOnlySet<Cell> cells, int steps, float spread, float lift, Func<float, float, float, float>? bump)
    {
        var known = new Dictionary<(int, int), float>();
        float Corner(int column, int row)
        {
            if (!known.TryGetValue((column, row), out var height))
            {
                var (x, z) = (column * Cell / steps, row * Cell / steps);
                known[(column, row)] = height = land.HeightAt(x, z) + Over(Value(cells, spread, x, z), lift, bump, x, z);
            }
            return height;
        }
        return (x, z) =>
        {
            var (column, row) = (Mathf.FloorToInt(x * steps / Cell), Mathf.FloorToInt(z * steps / Cell));
            var (right, down) = ((x * steps / Cell) - column, (z * steps / Cell) - row);
            var (b, c) = (Corner(column + 1, row), Corner(column, row + 1));
            // The two faces of `Over`.
            return right + down <= 1
                ? Corner(column, row) is var a ? a + ((b - a) * right) + ((c - a) * down) : 0
                : Corner(column + 1, row + 1) is var d ? d + ((c - d) * (1 - right)) + ((b - d) * (1 - down)) : 0;
        };
    }

    // At the border it goes into the ground, so nobody sees an edge in the air.
    private static float Over(float value, float lift, Func<float, float, float, float>? bump, float x, float z) =>
        (lift + (bump?.Invoke(x, z, value) ?? 0)) * Mathf.SmoothStep(Border * 0.5f, Border * 1.2f, value);

    /// <summary>The cells that the surface covers: the ones of the shape, and each small hole that it closes.</summary>
    public static IEnumerable<Cell> Covered(IReadOnlyCollection<Cell> cells, float spread)
    {
        var inside = cells.ToHashSet();
        return cells.SelectMany(Around).Distinct()
            .Where(cell => inside.Contains(cell) || Value(inside, spread, (cell.C + 0.5f) * Cell, (cell.R + 0.5f) * Cell) > Border);
    }

    // How far a place is inside the shape. The surface shows from the value of the border.
    private static float Value(IReadOnlySet<Cell> inside, float spread, float x, float z)
    {
        var (column, row) = (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
        var sum = 0f;
        for (var r = row - 1; r <= row + 1; r++)
        {
            for (var c = column - 1; c <= column + 1; c++)
            {
                if (inside.Contains(new(c, r)))
                {
                    var apart = new Vector2((x / Cell) - c - 0.5f, (z / Cell) - r - 0.5f).Length() / spread;
                    var near = Mathf.Max(0, 1 - (apart * apart));
                    sum += near * near;
                }
            }
        }
        return sum;
    }

    public static IEnumerable<Cell> Around(Cell cell)
    {
        for (var r = cell.R - 1; r <= cell.R + 1; r++)
        {
            for (var c = cell.C - 1; c <= cell.C + 1; c++)
            {
                yield return new(c, r);
            }
        }
    }

    /// <summary>A mesh of such points. The light is soft from face to face.</summary>
    public static ArrayMesh Of((List<Vector3> Places, List<Color> Colors, List<int> Faces) ground)
    {
        var (places, colors, faces) = ground;
        var normals = new Vector3[places.Count];
        for (var i = 0; i < faces.Count; i += 3)
        {
            var (a, b, c) = (places[faces[i]], places[faces[i + 1]], places[faces[i + 2]]);
            var way = (c - a).Cross(b - a);
            for (var j = 0; j < 3; j++)
            {
                normals[faces[i + j]] += way;
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = places.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.Select(way => (way.Y < 0 ? -way : way).Normalized()).ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        var mesh = new ArrayMesh();
        if (faces.Count > 0)
        {
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        }
        return mesh;
    }
}
