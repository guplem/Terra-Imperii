using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>The thin furrows with water that go from the end of a canal into a field.</summary>
internal static class FurrowMesh
{
    private const float HalfWidth = 0.34f;

    // It begins inside the canal, nearly as wide as the water there, and gets thin on this way.
    private const float Back = 0.9f;
    private const float Narrows = 2.2f;

    // The strip lies like paint on the earth.
    private const float Over = 0.02f;

    // The rows go up and down, so the points are near to each other. With fewer ones, the earth cuts the water.
    private const float Step = 0.1f;
    private static readonly float[] Sides = [-1, -0.75f, -0.5f, -0.25f, 0, 0.25f, 0.5f, 0.75f, 1];

    /// <summary>All furrows of the canals in these fields, or null.</summary>
    /// <param name="land">The land below.</param>
    /// <param name="shape">All canals.</param>
    /// <param name="fields">The fields near them.</param>
    /// <param name="firm">The cells of roads and houses.</param>
    public static ArrayMesh? Make(LandView land, ChannelShape shape, IEnumerable<CellList> fields, HashSet<Cell> firm)
    {
        var sheet = new SurfaceTool();
        sheet.Begin(Mesh.PrimitiveType.Triangles);
        var ends = shape.Ends.Where(end => end.HasWater).ToList();
        var count = 0;
        foreach (var field in ends.Count == 0 ? [] : fields)
        {
            var cells = field.ToHashSet();
            var near = ends.Where(end => Patch.Around(end.Cell).SelectMany(Patch.Around).Any(cells.Contains)).ToList();
            if (near.Count == 0)
            {
                continue;
            }
            var across = FieldView.Across(land, field);
            var soil = FieldView.SoilOf(land, cells, across);
            foreach (var end in near)
            {
                foreach (var furrow in FieldFurrows.From(end with { X = end.X - (end.WayX * Back), Z = end.Z - (end.WayZ * Back) }, cells, (across.X, across.Y), FieldView.Row, firm))
                {
                    count = Add(sheet, [.. Fine(furrow)], (float)end.WetSince, count, (x, z, along) => Mathf.Max(
                        along < Back ? (float)end.Level : 0,
                        Mathf.Max((float)(shape.FloorAt(x, z, land.HeightAt(x, z)) ?? 0), soil(x, z))));
                }
            }
        }
        return count == 0 ? null : sheet.Commit();
    }

    // More points on the same way.
    private static IEnumerable<FurrowPoint> Fine(FurrowPoint[] furrow)
    {
        for (var i = 0; i < furrow.Length - 1; i++)
        {
            var (from, to) = (furrow[i], furrow[i + 1]);
            var count = Math.Max(1, Mathf.CeilToInt((to.Along - from.Along) / Step));
            for (var j = 0; j < count; j++)
            {
                var share = j / (double)count;
                yield return new(Mathf.Lerp(from.X, to.X, share), Mathf.Lerp(from.Z, to.Z, share), Mathf.Lerp(from.Along, to.Along, share), Mathf.Lerp(from.Left, to.Left, share));
            }
        }
        yield return furrow[^1];
    }

    private static int Add(SurfaceTool sheet, FurrowPoint[] furrow, float since, int count, Func<float, float, float, float> floor)
    {
        for (var i = 0; i < furrow.Length; i++)
        {
            // The way over some points, so that the border has no corners.
            var (before, after) = (furrow[Math.Max(i - 3, 0)], furrow[Math.Min(i + 3, furrow.Length - 1)]);
            var side = new Vector2((float)(after.X - before.X), (float)(after.Z - before.Z)).Normalized().Orthogonal();
            var along = (float)furrow[i].Along;
            var wide = HalfWidth * Mathf.Lerp(1.7f, 1, Mathf.SmoothStep(0, Narrows, along));
            foreach (var part in Sides)
            {
                var place = new Vector2((float)furrow[i].X, (float)furrow[i].Z) + (side * part * wide);
                sheet.SetUV(new(part, (float)furrow[i].Along));
                sheet.SetUV2(new((float)furrow[i].Left, since));
                sheet.SetNormal(Vector3.Up);
                sheet.AddVertex(new(place.X, floor(place.X, place.Y, along) + Over, place.Y));
            }
            for (var j = 0; i > 0 && j < Sides.Length - 1; j++)
            {
                var (a, b) = (count + ((i - 1) * Sides.Length) + j, count + (i * Sides.Length) + j);
                foreach (var corner in (ReadOnlySpan<int>)[a, b, a + 1, a + 1, b, b + 1])
                {
                    sheet.AddIndex(corner);
                }
            }
        }
        return count + (furrow.Length * Sides.Length);
    }
}
