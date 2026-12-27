using Godot;
using Terra.Game.Land;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Farms;

/// <summary>One field. Its rows are level on a hill, as a farmer makes them.</summary>
internal sealed partial class FieldView : Node3D
{
    /// <summary>The width of a row.</summary>
    public const float Row = 0.8f;

    /// <summary>How far the soil of a plot reaches, for <see cref="Patch"/>.</summary>
    public const float Spread = 1.32f;
    private const int Steps = 5;
    private const float Between = 0.62f;
    private const float Lift = 0.07f;

    // The shader makes each plant small before this distance. The rest of the field gives the room for its size.
    private const float PlantRange = 330 + 80;
    private const int Values = 16;

    // The earth of a new field spreads, and that of an old one goes away.
    private const float Seconds = 0.9f;

    private readonly MultiMesh _plants;
    private readonly int[] _plotOf;
    private readonly float[] _values;
    private readonly MeshInstance3D _soil;
    private float _shown;
    private bool _leaves;

    public FieldView(LandView land, ShaderMaterial soil, Material plants, Mesh tuft, Field field, bool isNew)
    {
        _shown = isNew ? 0 : 1;
        var across = Across(land, field.Cells);
        soil.SetShaderParameter("across", across);
        soil.SetShaderParameter("row_width", Row);
        AddChild(_soil = new MeshInstance3D
        {
            Mesh = Patch.Over(land, field.Cells, Steps, Spread, Lift, Bump(across)),
            MaterialOverride = soil,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _soil.SetInstanceShaderParameter("shown", _shown);
        (_plotOf, _values) = Plant(land, field.Cells, across);
        _plants = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = tuft,
            InstanceCount = _plotOf.Length,
        };
        AddChild(new MultiMeshInstance3D
        {
            Multimesh = _plants,
            MaterialOverride = plants,
            VisibilityRangeEnd = PlantRange,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    /// <summary>The rules know this field no more. Its earth and its plants go away softly, and then this node too.</summary>
    public void Leave() => _leaves = true;

    public override void _Process(double delta)
    {
        var before = _shown;
        _shown = Mathf.MoveToward(_shown, _leaves ? 0 : 1, (float)delta / Seconds);
        if (_shown == before)
        {
            return;
        }
        _soil.SetInstanceShaderParameter("shown", _shown);
        if (!_leaves)
        {
            return;
        }
        for (var i = 0; i < _plotOf.Length; i++)
        {
            _values[(i * Values) + 12] *= _shown / before;
        }
        _plants.Buffer = _values;
        if (_shown <= 0)
        {
            QueueFree();
        }
    }

    /// <summary>Gives each plant the growth of its plot.</summary>
    public void Grow(SimWorld world, Field field, long now)
    {
        var growth = new float[field.Cells.Count];
        var climate = Climate.Of(world);
        for (var i = 0; i < growth.Length; i++)
        {
            var plot = world.Get<Plot>(field.Plot(i));

            // Seeds in the ground show as very small plants, so that the player sees the work.
            growth[i] = plot.IsBare ? 0 : 0.03f + (plot.Growth(now, climate) * 0.00097f);
        }
        for (var i = 0; i < _plotOf.Length; i++)
        {
            _values[(i * Values) + 12] = growth[_plotOf[i]];
        }
        _plants.Buffer = _values;
    }

    /// <summary>The height of the earth of a field at a place, or of the ground beside it.</summary>
    public static Func<float, float, float> SoilOf(LandView land, IReadOnlySet<Cell> cells, Vector2 across) => Patch.Surface(land, cells, Steps, Spread, Lift, Bump(across));

    private static Func<float, float, float, float> Bump(Vector2 across) => (x, z, value) =>
    {
        var row = Mathf.PosMod(new Vector2(x, z).Dot(across) / Row, 1);
        return (0.5f - (0.5f * Mathf.Cos(row * Mathf.Tau))) * 0.10f * Mathf.SmoothStep(0.4f, 0.8f, value);
    };

    /// <summary>The way down the hill. On flat ground, the rows follow the longer side of the field.</summary>
    internal static Vector2 Across(LandView land, CellList cells)
    {
        var slope = Vector2.Zero;
        var (low, high) = (new Vector2(float.MaxValue, float.MaxValue), new Vector2(float.MinValue, float.MinValue));
        foreach (var cell in cells)
        {
            var (x, z) = ((cell.C * 2f) + 1, (cell.R * 2f) + 1);
            slope += new Vector2(land.HeightAt(x + 2, z) - land.HeightAt(x - 2, z), land.HeightAt(x, z + 2) - land.HeightAt(x, z - 2));
            (low, high) = (low.Min(new Vector2(x, z)), high.Max(new Vector2(x, z)));
        }
        var steep = slope.Length() / cells.Count / 4;
        var size = high - low;
        var flat = size.X > size.Y ? Vector2.Down : Vector2.Right;
        return steep < 0.025f ? flat.Rotated(0.12f) : slope.Normalized();
    }

    private static (int[] PlotOf, float[] Values) Plant(LandView land, CellList cells, Vector2 across)
    {
        var place = cells.Select((cell, i) => (cell, i)).ToDictionary(item => item.cell, item => item.i);
        var along = across.Orthogonal();
        var corners = cells.Select(cell => new Vector2((cell.C * 2f) + 1, (cell.R * 2f) + 1)).ToArray();
        var (rows, steps) = (corners.Select(at => at.Dot(across)).ToArray(), corners.Select(at => at.Dot(along)).ToArray());
        List<int> plots = [];
        List<float> values = [];
        for (var row = Mathf.FloorToInt((rows.Min() - 2) / Row); row <= (rows.Max() + 2) / Row; row++)
        {
            for (var step = Mathf.FloorToInt((steps.Min() - 2) / Between); step <= (steps.Max() + 2) / Between; step++)
            {
                var shift = (SoftNoise.Hash(row, step, 301) - 0.5f) * 0.3f;
                var at = (across * ((row + 0.5f) * Row)) + (along * ((step + shift) * Between));
                if (!place.TryGetValue(new(Mathf.FloorToInt(at.X / 2), Mathf.FloorToInt(at.Y / 2)), out var plot))
                {
                    continue;
                }
                var basis = new Basis(Vector3.Up, SoftNoise.Hash(row, step, 302) * Mathf.Tau).Scaled(Vector3.One * (0.9f + (SoftNoise.Hash(row, step, 303) * 0.25f)));
                plots.Add(plot);
                values.AddRange(
                [
                    basis.X.X, basis.Y.X, basis.Z.X, at.X,
                    basis.X.Y, basis.Y.Y, basis.Z.Y, land.HeightAt(at.X, at.Y) + 0.12f,
                    basis.X.Z, basis.Y.Z, basis.Z.Z, at.Y,
                    0, SoftNoise.Hash(row, step, 304), 0, 0,
                ]);
            }
        }
        return ([.. plots], [.. values]);
    }
}
