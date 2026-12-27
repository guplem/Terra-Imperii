using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Play.Falls;
using Terra.Sim.Goods;

namespace Terra.Game.Falls;

/// <summary>
/// The trunk that comes apart into its logs. Each thick length gives two logs, so all the wood of the pile comes from the
/// trunk. Each log rolls the short way to its own place in the pile.
/// </summary>
internal sealed partial class TrunkLogs : Node3D
{
    private const float Radius = GoodMeshes.LogRadius;
    private const float Length = GoodMeshes.LogLength;

    // The middle of one half of a round trunk is so far from the split, in radii.
    private const float HalfWay = 0.4244f;
    private const float Gap = 0.09f;

    // The rough end of the trunk covers the ends of the logs until the trunk is bare.
    private const float Inside = 0.045f;
    private const float Corner = Mathf.Pi / 4;

    private readonly FallingTree _tree;
    private readonly LandView _land;
    private readonly List<Piece> _pieces = [];
    private readonly Vector3 _along;
    private Vector3 _aside;

    // Over all the logs of an older pile.
    private float _top = float.MinValue;

    public TrunkLogs()
        : this(null!, 0, null!, null!)
    {
    }

    public TrunkLogs(FallingTree tree, int logs, LandView land, Material paint)
    {
        (_tree, _land) = (tree, land);
        if (tree is null)
        {
            return;
        }
        _along = new(tree.Along.X, 0, tree.Along.Y);
        _aside = new(-tree.Along.Y, 0, tree.Along.X);
        var tint = land.Forest.CopyOf(tree.Tree).Tint;
        var bark = TreeMeshes.BarkOf(tree.Tree.Shape) * tint;
        for (var i = 0; i < logs; i++)
        {
            // With an odd number, the thin upper end stays whole.
            var (length, isWhole) = (i / 2, i == logs - 1 && logs % 2 == 1);
            var node = new MeshInstance3D { Mesh = GoodLooks.Wood.Mesh, MaterialOverride = paint, Visible = false };
            node.SetInstanceShaderParameter("bark", new Vector3(bark.R, bark.G, bark.B));
            node.SetInstanceShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
            AddChild(node);
            _pieces.Add(new(node, length, isWhole ? 0 : i % 2 == 0 ? 1 : -1));
        }
    }

    public bool HasPlaces { get; private set; }

    /// <summary>Gives each log its place in the pile, and the way to it. An empty list leaves the logs where they are.</summary>
    /// <param name="places">The place of each log, the lower ones first.</param>
    /// <param name="isOnOthers">Older logs lie there. This is rare: no other ground around the tree was free.</param>
    public void GoTo(IReadOnlyList<Transform3D> places, bool isOnOthers)
    {
        HasPlaces = true;
        if (places.Count < _pieces.Count)
        {
            return;
        }
        float Aside(Vector3 place) => (place - _tree.Position).Dot(_aside);
        if (places.Average(place => Aside(place.Origin)) < 0)
        {
            _aside = -_aside;
        }

        // The log that is nearest to the pile goes first and to the farthest place, so no log goes through another one.
        var order = _pieces.OrderByDescending(piece => piece.Side).ThenBy(piece => piece.Length).ToList();
        _top = isOnOthers ? places.Max(place => place.Origin.Y) + (3 * Radius) : float.MinValue;
        var free = isOnOthers ? [.. places] : places.OrderByDescending(place => Mathf.Snapped(Aside(place.Origin), 0.1f) - (place.Origin.Y * 0.01f)).ToList();
        _pieces.Clear();
        _pieces.AddRange(order);
        for (var i = 0; i < order.Count; i++)
        {
            order[i].To = free[i];
        }
    }

    /// <summary>Shows the logs at a moment after the last blow, in seconds.</summary>
    public void Show(float now)
    {
        if (now < TreeFall.BranchesGo)
        {
            return;
        }

        // The straight trunk grows in the tree, while the bark of the tree goes back into it.
        var grown = Mathf.Lerp(0.55f, 1, Mathf.SmoothStep(TreeFall.BranchesGo, TreeFall.Bare - 0.1f, now));
        var open = Mathf.SmoothStep(TreeFall.Bare, TreeFall.Rolls, now);
        for (var i = 0; i < _pieces.Count; i++)
        {
            Put(_pieces[i], TreeFall.Way(i, _pieces.Count, now), grown, open);
        }
    }

    /// <summary>The places of the logs that came to rest between two moments.</summary>
    public IEnumerable<Transform3D> Arrived(float before, float now) =>
        _pieces.Where((piece, i) => piece.To is not null && TreeFall.Way(i, _pieces.Count, before) < 0.93f && TreeFall.Way(i, _pieces.Count, now) >= 0.93f)
            .Select(piece => piece.To!.Value);

    private void Put(Piece piece, float way, float grown, float open)
    {
        // Where the piece is in the trunk. The cuts open a little before the logs roll.
        var (from, to) = (piece.Length * Length / _tree.Long, (piece.Length + 1) * Length / _tree.Long);
        var thick = new Vector2(_tree.ThickAt(from), _tree.ThickAt(to)) * grown;
        var split = piece.Side == 0 ? 0 : HalfWay * (thick.X + thick.Y) / 2;
        var middle = _tree.Transform * _tree.Middle(Inside + ((piece.Length + 0.5f) * Length) + (open * Gap * piece.Length));
        var start = middle + (_aside * piece.Side * (split + (open * Gap / 2)));
        var axis = _tree.Basis.Y;

        // A pile that lay there before can have any turn, so a log goes with its nearest end first.
        var end = piece.To ?? new Transform3D(Facing(axis, 0), start - (Facing(axis, 0).Y * Radius));
        var isTurned = axis.Dot(end.Basis.X) < 0;
        var first = isTurned ? -axis : axis;
        var goal = end * new Vector3(0, Radius, 0);

        // It rolls to the side first, and then it also slides along the trunk.
        var (rolled, slid) = (Mathf.SmoothStep(0, 0.9f, way), Mathf.SmoothStep(0.1f, 1, way));
        var move = goal - start;
        var side = move - (_along * move.Dot(_along));
        var place = start + (side * rolled) + (_along * move.Dot(_along) * slid);
        var raw = 1 - Mathf.SmoothStep(0.1f, 0.85f, way);

        // The angles of the log around itself. A roll without a slip ends at the angle that it has in the pile.
        var last = Around(end.Basis.X, end.Basis.Y);
        var roll = Vector3.Up.Cross(side with { Y = 0 }).Dot(end.Basis.X) / Radius;
        var toSplit = piece.Side == 0 ? 0 : Around(first, -_aside * piece.Side);

        // A corner of the log must be at each end of the split side, so the way to that side is between two corners.
        var spun = toSplit - (last - roll);
        var fits = (Mathf.Round((spun / Corner) - 0.5f) + 0.5f) * Corner;
        roll -= spun - fits;
        var basis = Facing(first.Slerp(end.Basis.X, slid).Normalized(), last - (roll * (1 - rolled)));

        // It falls from the trunk to the ground, and it goes up only at the end, on other logs.
        var over = Mathf.Lerp(Mathf.Lerp((thick.X + thick.Y) / 2, split + (Radius * 0.5f), piece.Side == 0 ? 0 : 1), Radius, 1 - raw);
        var ground = _land.GroundAt(place.X, place.Z) + over;
        var seconds = way * TreeFall.RollTime;
        var high = Mathf.Max(start.Y - (4.9f * seconds * seconds), Mathf.Min(ground, start.Y + (seconds * 2)));
        if (_top > float.MinValue)
        {
            // People lift it over the older logs, and then they lay it down.
            place = start.Lerp(goal, Mathf.SmoothStep(0.25f, 0.75f, way));
            high = Mathf.Lerp(start.Y, Mathf.Max(_top, start.Y), Mathf.SmoothStep(0, 0.3f, way));
        }
        place.Y = _top > float.MinValue ? Mathf.Lerp(high, goal.Y, Mathf.SmoothStep(0.72f, 1, way)) : Mathf.Lerp(high, goal.Y, Mathf.SmoothStep(0.55f, 0.95f, way));

        piece.Node.Visible = true;
        piece.Node.Transform = way >= 1 ? end : new(basis, place - (basis.Y * Radius));
        piece.Node.SetInstanceShaderParameter("raw", raw);
        piece.Node.SetInstanceShaderParameter("opened", open);
        piece.Node.SetInstanceShaderParameter("thick", isTurned ? new Vector2(thick.Y, thick.X) : thick);
        piece.Node.SetInstanceShaderParameter("split", new Vector3(Mathf.Cos(fits), Mathf.Sin(fits), split));
    }

    // A turn with X along the log. With the angle 0, Y is as far up as it can be.
    private static Basis Facing(Vector3 along, float angle)
    {
        var up = (Vector3.Up - (along * along.Y)).Normalized();
        return new Basis(along, angle) * new Basis(along, up, along.Cross(up));
    }

    // The angle of a direction around a log, from the upper side.
    private static float Around(Vector3 along, Vector3 way)
    {
        var up = (Vector3.Up - (along * along.Y)).Normalized();
        return Mathf.Atan2(way.Dot(along.Cross(up)), way.Dot(up));
    }

    /// <param name="Node">The picture of the log.</param>
    /// <param name="Length">The length of the trunk that it comes from, from the cut.</param>
    /// <param name="Side">1 for the half next to the pile, -1 for the other half, and 0 for a whole length.</param>
    private sealed record Piece(MeshInstance3D Node, int Length, int Side)
    {
        public Transform3D? To { get; set; }
    }
}
