using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>
/// The holes of the canals in the ground. The land of the rules never changes, and its mesh is one point for each two
/// metres. So the shader leaves out the pixels of a ditch, and <see cref="CanalView"/> puts the ditch there.
/// </summary>
internal sealed class DitchHoles(Relief relief)
{
    private List<TerrainMesh.Piece> _pieces = [];
    private Material? _whole;
    private ShaderMaterial? _dug;
    private ShaderMaterial[] _painted = [];
    private ImageTexture? _map;
    private CanalFloor? _floor;

    /// <param name="pieces">The ground.</param>
    /// <param name="whole">The material of a piece with no canal.</param>
    /// <param name="dug">The one of a piece with a canal.</param>
    /// <param name="grass">No grass grows over the water.</param>
    public void Begin(List<TerrainMesh.Piece> pieces, Material whole, ShaderMaterial dug, ShaderMaterial grass) =>
        (_pieces, _whole, _dug, _painted) = (pieces, whole, dug, [dug, grass]);

    /// <param name="floor">The canals of now.</param>
    /// <param name="sites">Where people dig. No grass grows there.</param>
    public void Show(CanalFloor floor, HashSet<Cell> sites)
    {
        _floor = floor;
        var shape = floor.Shape;
        Paint(DitchMap.Of(shape, sites));
        const int tile = 16;
        var tiles = shape.Cells.SelectMany(item => Patch.Around(item.Cell)).Select(cell => (cell.C / tile, cell.R / tile)).ToHashSet();
        foreach (var piece in _pieces)
        {
            var isDug = tiles.Any(at => (at.Item1 * tile) + tile > piece.Column && at.Item1 * tile < piece.Column + piece.Cells
                && (at.Item2 * tile) + tile > piece.Row && at.Item2 * tile < piece.Row + piece.Cells);
            piece.Node.MaterialOverride = isDug ? _dug : _whole;
        }
    }

    private void Paint(DitchMap map)
    {
        var image = Image.CreateFromData(map.Columns, map.Rows, false, Image.Format.R8, map.Values);
        if (_map?.GetSize() == new Vector2(map.Columns, map.Rows))
        {
            _map.Update(image);
        }
        else
        {
            _map = ImageTexture.CreateFromImage(image);
        }
        foreach (var material in _painted)
        {
            material.SetShaderParameter("ditch_map", _map);
            material.SetShaderParameter("ditch_area", map.Area);
        }
    }

    /// <summary>The height below a foot.</summary>
    public float FloorAt(float x, float z, float ground) => _floor?.At(x, z, ground) ?? ground;

    /// <summary>The heights below a cart with its middle at this place.</summary>
    public Func<float, float, float> BelowWheels(Vector2 middle) => _floor?.BelowWheels(middle, relief.HeightAt) ?? relief.HeightAt;

    /// <summary>The height of the water around a foot in a canal, or null outside: see <see cref="CanalFloor.WaterAt"/>.</summary>
    public float? WaterAt(float x, float z) => _floor?.WaterAt(x, z);
}
