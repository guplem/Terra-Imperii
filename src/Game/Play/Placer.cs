using Godot;
using Terra.Game.Buildings;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Roads;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// The see-through building at the pointer, and the ground that it takes. The rules say if it fits, and this class only
/// shows the answer. It also shows the orders that wait during a pause.
/// </summary>
internal sealed partial class Placer(PlayState play, LandView land, Paints paints, RoadCity roads) : Node3D
{
    // A slanted building can stand anywhere, so the pointer has a new place in each picture. The rules check it only so
    // often, in seconds. Between two checks, only the picture follows.
    private const float CheckSeconds = 0.07f;

    // How fast the picture turns to a new angle.
    private const float TurnSpeed = 22;

    // The houses so near give their angle to the building, in millimetres.
    private const int Neighbors = 20_000;

    // The building goes to the suggested place from this distance, in millimetres. A hand needs some help.
    private const int Magnet = 6_000;

    private static readonly Color Waits = new("ffd36b");

    private readonly Dictionary<Draft, Node3D> _waiting = [];
    private IReadOnlyList<Order> _waitingRoads = [];
    private Node3D? _roadPicture;
    private readonly ForeignLand _foreign = new();
    private readonly Ways _ways = new();
    private Node3D? _shown;
    private Node3D? _good;
    private Building? _suggested;
    private Building? _free;
    private Vector2? _start;
    private Vector2 _at;
    private Vector2 _pointer;
    private (Design, Position, int, Cell?, long, Building?)? _seen;
    private readonly TurnHand _hand = new();
    private BuildingView? _view;
    private float _angle;
    private float _waited;

    /// <summary>What the pointer holds, or null.</summary>
    public Draft? Draft { get; private set; }

    /// <summary>The city whose land the building would take, or null.</summary>
    public int? Host { get; private set; }

    /// <summary>The building fits, but nobody can walk there.</summary>
    public bool HasNoWay { get; private set; }

    /// <summary>The angle of the front, from 0 to 359.</summary>
    public int Degrees
    {
        get => _hand.Degrees;
        set => _hand.Degrees = value;
    }

    public bool IsDragging => _start is not null;

    public static bool HasDrag(BuildingType type) => BuildingKinds.RoleOf(type) is Role.Farm or Role.Road or Role.Canal || BuildingKinds.Of(type, Civilization.Rome).Deck is not null;

    /// <summary>One step of the wheel.</summary>
    public void Turn(int side) => _hand.Turn(side * Step);

    /// <summary>The key goes down: a tap, or the start of a free turn.</summary>
    public void Press(int side)
    {
        if (play.Digs || HasDrag(play.Type))
        {
            Turn(side);
            return;
        }
        _hand.Press(side * Step);
    }

    public void LetGo() => _hand.LetGo(Plain(_pointer), Plain(_at));

    // The rock says how a quarry stands, so only its four sides are left.
    private int Step => play.Digs ? 2 * TurnHand.Tap : TurnHand.Tap;

    /// <summary>The start of a drag, for a field, a road or a canal.</summary>
    public void Begin(Vector2 place) => _start = place;

    public void End() => _start = null;

    public void MoveTo(Vector2 place) => _pointer = place;

    // A slanted building goes in steps of a quarter of a metre, and a straight one from cell to cell.
    private Position Spot => Degrees % 90 == 0 ? Cell.Of(Millimetres(_at)).Center : new((int)Mathf.Round(_at.X * 4) * 250, (int)Mathf.Round(_at.Y * 4) * 250);

    private void Follow(float seconds)
    {
        var angles = _hand.IsHolding
            ? play.World.Ours<Building>().Where(item => !item.Component.Kind.Open && Sim.Actions.Reach.Near(item.Component.Middle, Millimetres(_at), Neighbors)).Select(item => item.Component.Degrees)
            : [];
        _hand.Follow(seconds, Plain(_pointer), Plain(_at), angles);
        if (!_hand.IsHolding)
        {
            var place = _hand.PlaceFor(Plain(_pointer));
            _at = new(place.X, place.Y);
        }
        if (_view is { } view && Draft is { } draft)
        {
            // The picture turns softly and never waits for the rules.
            _angle = Mathf.LerpAngle(_angle, BuildingModel.Angle(play.Digs || _start is not null ? draft.Building.Degrees : Degrees), 1 - Mathf.Exp(-TurnSpeed * seconds));
            view.Basis = new(Vector3.Up, _angle);
            _shown!.Position = draft.Building.Slant is null || _start is not null ? Vector3.Zero : new Vector3(Spot.X - draft.Building.Middle.X, 0, Spot.Z - draft.Building.Middle.Z) / 1000;
        }
    }

    private static System.Numerics.Vector2 Plain(Vector2 place) => new(place.X, place.Y);

    public override void _Process(double delta)
    {
        ShowWaiting();
        if (play.Mode != Mode.Placing)
        {
            _free = null;
            ShowSuggested();
            (Draft, _seen, _start) = (null, null, null);
            _shown?.QueueFree();
            (_shown, _view) = (null, null);
            _hand.End();
            return;
        }
        Follow((float)delta);
        var world = play.World;
        var cell = Cell.Of(Millimetres(_at));
        var start = _start is { } from ? Cell.Of(Millimetres(from)) : (Cell?)null;

        // The check reads every tree, so it runs only after a move or a change of the world.
        var waiting = play.Clock.Waiting;
        var changes = waiting.Count + world.Revision<Building>() + world.Revision<Sim.Terrain.Tree>() + world.Revision<Sim.Goods.Pile>() + world.Revision<PendingOrder>();
        var now = (play.Held, Spot, Degrees, start, changes, play.Suggested);
        if (now == _seen)
        {
            return;
        }

        // The click asks with no time, and it needs the answer for exactly this place.
        _waited += (float)delta;
        if (_seen is not null && delta > 0 && _waited < CheckSeconds && (Degrees % 90 != 0 || _hand.IsHolding))
        {
            return;
        }
        (_seen, _waited) = (now, 0);
        var (turn, lean) = play.Digs ? ((Degrees + 45) / 90 % 4, 0) : (Degrees / 90, Degrees % 90);
        var drafts = Waiting.Drafts(world, waiting);
        _free = play.Suggested is { } wished && Draft.At(world, wished.Type, wished.Middle, wished.Turn).Among(drafts).Fits ? wished : null;
        Draft = (BuildingKinds.RoleOf(play.Type), _start) switch
        {
            (Role.Road, { } first) => Draft.Road(world, Cell.Of(Millimetres(first)), cell),
            (Role.Canal, _) => Draft.Canal(world, start ?? cell, cell, drafts),
            (Role.Farm, { } first) when start != cell => Draft.Farm(world, play.Type, Millimetres(first), Millimetres(_at), lean),
            _ when BuildMenu.KindOf(world, play.Held).Deck is not null => Draft.Bridge(world, play.Held, start ?? cell, start is null ? null : cell, _ways),
            _ when play.Digs => play.Ground.Snap(Millimetres(_at), turn),
            _ when _free is { } good && good.Degrees == Degrees && Millimetres(_at) is var spot && Math.Abs(spot.X - good.Middle.X) < Magnet && Math.Abs(spot.Z - good.Middle.Z) < Magnet => Draft.At(world, good.Type, good.Middle, good.Turn),
            _ => Draft.At(world, play.Held, Millimetres(_at), turn, lean),
        };
        Draft = Draft.Among(drafts);
        _shown?.QueueFree();
        Host = _foreign.Host(world, Draft);
        HasNoWay = Draft.HasNoWay(world, _ways);
        var isTurning = _view is not null;
        _shown = Picture(Draft, !Draft.Fits ? Marks.Refused : Host is null && !HasNoWay ? Marks.Fits : Marks.Risky, drafts);
        AddChild(_shown);
        _view = _shown.GetChildren().OfType<BuildingView>().FirstOrDefault();
        _angle = isTurning ? _angle : BuildingModel.Angle(Draft.Building.Degrees);
        if (_view is not null)
        {
            _view.Basis = new(Vector3.Up, _angle);
        }
        ShowSuggested();
    }

    /// <summary>The middle of what the pointer holds.</summary>
    public Vector2 Middle => Draft is { } draft && !draft.IsLine ? new(draft.Building.Middle.X / 1000f, draft.Building.Middle.Z / 1000f) : _at;

    private static Position Millimetres(Vector2 place) => new((int)(Mathf.Max(0, place.X) * 1000), (int)(Mathf.Max(0, place.Y) * 1000));

    private void ShowWaiting()
    {
        if (!play.Clock.IsPaused && !play.Clock.IsShared && _waiting.Count == 0 && _roadPicture is null)
        {
            return;
        }
        var drafts = Waiting.Drafts(play.World, play.Clock.Waiting);
        // One waiting road can bend the end of another one and share its cells, so one picture has all of them.
        var planned = drafts.Where(IsRoad).ToList();
        if (!_waitingRoads.SequenceEqual(planned.Select(draft => draft.Order)))
        {
            _waitingRoads = [.. planned.Select(draft => draft.Order)];
            _roadPicture?.QueueFree();
            _roadPicture = null;
            if (planned.Count > 0)
            {
                AddChild(_roadPicture = new Node3D());
                Road(_roadPicture, [.. PlannedRoads(planned)], roads.With(PlannedRoads(planned)), Waits);
            }
        }
        foreach (var gone in _waiting.Keys.Where(draft => !drafts.Any(other => other.Order == draft.Order)).ToList())
        {
            _waiting[gone].QueueFree();
            _waiting.Remove(gone);
        }
        foreach (var draft in drafts.Where(draft => !IsRoad(draft) && !_waiting.Keys.Any(other => other.Order == draft.Order)))
        {
            AddChild(_waiting[draft] = Picture(draft, Waits));
        }
    }

    // The same shape as the road that comes, with its bend into the roads that are there. A cell that does not fit is not in it.
    private void Road(Node3D node, HashSet<Cell> cells, RoadShape shape, Color color)
    {
        cells.RemoveWhere(cell => !shape.Has(cell));
        var line = new RoadLine(shape, cells, RoadLine.ReadyHalf);
        Paint(node, Patch.Over(land, cells, 4, 0, 0.16f, value: (x, z) => line.Depth(new(x, z))), color);
    }

    private static bool IsRoad(Draft draft) => draft.Building.Role == Role.Road;

    private static IEnumerable<Cell> PlannedRoads(IEnumerable<Draft> drafts) => drafts.Where(IsRoad).SelectMany(draft => draft.Cells.Except(draft.Bad));

    // A soft patch on the ground says where the building fits well.
    private void ShowSuggested()
    {
        var next = play.Mode == Mode.Placing ? _free : null;
        if (next == _suggested)
        {
            return;
        }
        _suggested = next;
        _good?.QueueFree();
        _good = null;
        if (next is not null)
        {
            AddChild(_good = new Node3D());
            Paint(_good, Patch.Below(land, next, 1.12f, 0.16f, true), new Color("ffc02e"), 2);
        }
    }

    private void Area(Node3D node, IEnumerable<Cell> cells, Color color, float spread, float weight = 1) =>
        Paint(node, Patch.Over(land, [.. cells], 3, spread, 0.16f), color, weight);

    private static void Paint(Node3D node, Mesh mesh, Color color, float weight = 1)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://Play/area.gdshader") };
        paint.SetShaderParameter("tint", color);
        paint.SetShaderParameter("weight", weight);
        node.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint });
    }

    private Node3D Picture(Draft draft, Color answer, IReadOnlyList<Draft>? waiting = null)
    {
        var node = new Node3D();
        if (draft.IsLine)
        {
            var bad = draft.Bad.ToHashSet();
            if (IsRoad(draft))
            {
                Road(node, [.. draft.Cells.Except(bad)], roads.With(PlannedRoads((waiting ?? []).Append(draft))), answer);
                Area(node, bad, Marks.Refused, 1.05f);
                return node;
            }
            Area(node, draft.Cells.Where(cell => !bad.Contains(cell)), answer, 1.18f);
            Area(node, bad, Marks.Refused, 1.05f);
            return node;
        }
        if (draft.Building.Kind.Deck is not null)
        {
            // The colored ground is where the bridge stands on the banks.
            Area(node, draft.Building.Cells().Where(over => !Crossings.IsOver(draft.Building, over)), answer, 1.25f);
            var bridge = new BridgeView(land, paints, draft.Building);
            bridge.BecomeGhost(answer);
            node.AddChild(bridge);
            return node;
        }
        Paint(node, Patch.Below(land, draft.Building, 1.12f, 0.16f, true), answer);
        if (draft.Cells.Count > 0)
        {
            Area(node, draft.Cells, draft.Fits ? new Color("e9c65a") : answer, 1.32f);
        }
        var view = new BuildingView(land, paints, draft.Building);
        view.BecomeGhost(answer);
        node.AddChild(view);
        return node;
    }
}
